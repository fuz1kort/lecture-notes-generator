import os
import tempfile
import ydb
import boto3
import json
import logging
from pythonjsonlogger import jsonlogger
from audio_extract import extract_audio

# ====== LOGGER ======
class YcLoggingFormatter(jsonlogger.JsonFormatter):
    def add_fields(self, log_record, record, message_dict):
        super(YcLoggingFormatter, self).add_fields(log_record, record, message_dict)
        log_record['logger'] = record.name
        log_record['level'] = str.replace(str.replace(record.levelname, "WARNING", "WARN"), "CRITICAL", "FATAL")

logHandler = logging.StreamHandler()
logHandler.setFormatter(YcLoggingFormatter('%(message)s %(level)s %(logger)s'))

logger = logging.getLogger('ExtractAudioServiceLogger')
logger.propagate = False
logger.addHandler(logHandler)
logger.setLevel(logging.INFO)

# ====== GLOBALS ======
s3_client = None
driver = None
sqs = None
pool = None
table_name = None
queue_url = None

# ====== CLIENTS ======
def initialize_clients():
    global s3_client, sqs, driver, pool, table_name, queue_url
    logger.info("Initializing clients for ExtractAudioService...")

    try:
        access_key = os.getenv("AWS_ACCESS_KEY_ID")
        secret_key = os.getenv("AWS_SECRET_ACCESS_KEY")
        queue_url = os.getenv("MQ_URL")
        
        if s3_client is None:
            s3_client = boto3.client(
                service_name='s3',
                endpoint_url='https://storage.yandexcloud.net',
                aws_access_key_id=access_key,
                aws_secret_access_key=secret_key,
            )
            logger.info("S3 client initialized")

        if sqs is None:
            sqs = boto3.client(
                "sqs",
                endpoint_url=queue_url,
                aws_access_key_id=access_key,
                aws_secret_access_key=secret_key,
                region_name="ru-central1",
            )
            logger.info(f"SQS client initialized, queue URL: {queue_url}")

        if driver is None:
            driver = ydb.Driver(
                endpoint=os.getenv('YDB_ENDPOINT'),
                database=os.getenv('YDB_DATABASE'),
                credentials=ydb.iam.MetadataUrlCredentials(),
            )
            driver.wait(fail_fast=True, timeout=10)
            pool = ydb.SessionPool(driver)
            logger.info(f"YDB driver initialized, database: {os.getenv('YDB_DATABASE')}")

        if table_name is None:
            table_name = os.getenv('YDB_TABLE_NAME')
            logger.info(f"YDB table name: {table_name}")
    
        logger.info("Clients initialized successfully for ExtractAudioService")

    except Exception as e:
        logger.exception(f"Failed to initialize clients: {e}")

# ====== HELPERS ======
def send_to_queue(lecture_id, audio_object_key):
    logger.info(f"Sending lecture {lecture_id} and audio key {audio_object_key} to queue")
    try:
        message_body = json.dumps({
            "lecture_id": lecture_id,
            "audio_object_key": audio_object_key
        })
        sqs.send_message(
            QueueUrl=queue_url,
            MessageBody=message_body,
        )
        logger.info(f"Message for lecture {lecture_id} sent to queue successfully")
    except Exception as e:
        logger.exception(f"Failed to send message for lecture {lecture_id} to queue")

def update_status(lecture_id, status, error=None):
    query = f"""
    DECLARE $id AS Utf8;
    DECLARE $status AS Utf8;
    DECLARE $error AS Utf8?;

    UPDATE `{table_name}`
    SET status = $status,
        error_message = $error
    WHERE id = $id;
    """
    logger.info(f"Lecture {lecture_id}: updating status to {status}")
    pool.retry_operation_sync(
        lambda s: s.transaction().execute(
            s.prepare(query),
            {
                "$id": lecture_id,
                "$status": status,
                "$error": error
            },
            commit_tx=True,
        )
    )

# ====== CORE LOGIC ======
def process_extract_audio(lecture_id: str, video_object_key: str):
    try:
        update_status(lecture_id, "EXTRACTING_AUDIO")

        if not video_object_key:
            raise ValueError(f"No video_object_key found for lecture {lecture_id}")

        with tempfile.TemporaryDirectory() as tmp:
            video_path = f"{tmp}/video.mp4"
            audio_path = f"{tmp}/audio.wav"

            logger.info(f"Downloading video from S3: {video_object_key}")
            s3_client.download_file(os.getenv("BUCKET_NAME"), video_object_key, video_path)

            if not os.path.exists(video_path):
                logger.error(f"Downloaded video file not found: {video_path}")
                raise FileNotFoundError(video_path)

            logger.info(f"Extracting audio from {video_path} to {audio_path}")
            try:
                extract_audio(input_path=video_path, output_path=audio_path, output_format="wav")
            except Exception as e:
                logger.error(f"extract_audio failed with exception: {type(e).__name__}: {e}")
                if not os.path.exists(audio_path):
                    logger.error(f"Audio extraction failed AND file not found: {audio_path}")
                    raise RuntimeError(f"Failed to extract audio using 'extract_audio'. Exception was: {e}") from e
                else:
                    logger.warning(f"extract_audio raised an exception ({e}), but the output file {audio_path} exists. Proceeding.")

            if os.path.exists(audio_path):
                size = os.path.getsize(audio_path)
                logger.info(f"Audio extracted successfully: {audio_path}, size={size} bytes")
            else:
                logger.error(f"Audio extraction reported success but file not found: {audio_path}")
                raise FileNotFoundError(f"{audio_path} not found after extraction")

            audio_object_key = f"audio/{lecture_id}.wav"
            logger.info(f"Uploading audio to S3: {audio_object_key}")
            s3_client.upload_file(audio_path, os.getenv("BUCKET_NAME"), audio_object_key)
            logger.info(f"Audio uploaded successfully to S3: {audio_object_key}")

        update_status(lecture_id, "AUDIO_EXTRACTED")
        send_to_queue(lecture_id, audio_object_key)

        logger.info(f"Sent message to next queue for lecture {lecture_id}.")
        logger.info(f"Lecture {lecture_id} audio extraction completed successfully")

    except Exception as e:
        logger.error(f"Lecture {lecture_id} extraction processing error: {str(e)}")
        update_status(lecture_id, "ERROR", error=str(e))
        raise

# ====== TRIGGER ENTRYPOINT ======
def handler(event, context):
    logger.info(f"ExtractAudioFunction triggered with event: {event}")
    initialize_clients()

    for message in event.get("messages", []):
        body = message["details"]["message"]["body"]
        logger.info(f"Processing extraction message body: {body}")
        try:
            parsed_message = json.loads(body)
            lecture_id = parsed_message["lecture_id"]
            video_object_key = parsed_message["video_object_key"]
        except (json.JSONDecodeError, KeyError) as e:
            logger.error(f"Failed to parse message body '{body}': {e}")
            raise RuntimeError(f"Invalid message format: {e}")
        
        process_extract_audio(lecture_id, video_object_key)
    return {"status": "ok"}
