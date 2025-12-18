import os
import tempfile
import requests
import ydb
import boto3
import json
import logging
import urllib.parse
from pythonjsonlogger import jsonlogger

# ====== LOGGER ======
class YcLoggingFormatter(jsonlogger.JsonFormatter):
    def add_fields(self, log_record, record, message_dict):
        super(YcLoggingFormatter, self).add_fields(log_record, record, message_dict)
        log_record['logger'] = record.name
        log_record['level'] = str.replace(str.replace(record.levelname, "WARNING", "WARN"), "CRITICAL", "FATAL")

logHandler = logging.StreamHandler()
logHandler.setFormatter(YcLoggingFormatter('%(message)s %(level)s %(logger)s'))

logger = logging.getLogger('DownloadVideoServiceLogger')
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

YANDEX_DISK_API = "https://cloud-api.yandex.net/v1/disk/public/resources"

# ====== CLIENTS ======
def initialize_clients():
    global s3_client, sqs, driver, pool, table_name, queue_url
    logger.info("Initializing clients for DownloadVideoService...")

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
    
        logger.info("Clients initialized successfully for DownloadVideoService")

    except Exception as e:
        logger.exception(f"Failed to initialize clients: {e}")


# ====== HELPERS ======
def send_to_queue(lecture_id, video_object_key):
    logger.info(f"Sending lecture {lecture_id} and video key {video_object_key} to queue")
    try:
        message_body = json.dumps({
            "lecture_id": lecture_id,
            "video_object_key": video_object_key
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

def get_lecture(lecture_id):
    query = f"""
    DECLARE $id AS Utf8;

    SELECT title, video_url
    FROM `{table_name}`
    WHERE `id` = $id;
    """
    logger.info(f"Lecture {lecture_id}: fetching lecture data")
    result = pool.retry_operation_sync(
        lambda s: s.transaction().execute(
            s.prepare(query),
            {
                "$id": lecture_id
            }
        )
    )
    logger.info(f"Lecture {lecture_id}: rows returned={len(result[0].rows)}")
    if not result[0].rows:
        raise RuntimeError(f"Lecture {lecture_id} not found")
    return result[0].rows[0]

def validate_yandex_disk_link(url):
    logger.info(f"Validating Yandex Disk link: {url}")
    r = requests.get(YANDEX_DISK_API, params={"public_key": url})
    if r.status_code != 200:
        logger.error(f"Yandex Disk validation failed for {url}: {r.status_code} - {r.text}")
        raise ValueError(f"Invalid Yandex Disk public link: {url}")
    return r.json()

def download_file(download_url, path):
    logger.info(f"[download_file] Start downloading to: {os.path.abspath(path)}")
    with requests.get(download_url, stream=True) as r:
        r.raise_for_status()
        with open(path, "wb") as f:
            for chunk in r.iter_content(8192):
                f.write(chunk)
    logger.info(f"[download_file] Download finished: {os.path.abspath(path)}, size={os.path.getsize(path)} bytes")


# ====== CORE LOGIC ======
def process_download_video(lecture_id: str):
    try:
        update_status(lecture_id, "PROCESSING")

        lecture = get_lecture(lecture_id)
        meta = validate_yandex_disk_link(lecture["video_url"])
        download_url = meta.get("file")
        if not download_url:
            raise ValueError("Could not retrieve download URL from Yandex Disk metadata.")

        with tempfile.NamedTemporaryFile(suffix=".mp4", delete=False) as temp_video_file:
            video_path = temp_video_file.name

        logger.info(f"Downloading video to temporary file: {video_path}")
        update_status(lecture_id, "DOWNLOADING_VIDEO")
        download_file(download_url, video_path)

        if not os.path.exists(video_path):
            logger.error(f"Video file not found after download: {video_path}")
            raise FileNotFoundError(video_path)

        video_object_key = f"video/{lecture_id}.mp4"
        logger.info(f"Uploading video to S3: {video_object_key}")
        s3_client.upload_file(video_path, os.getenv("BUCKET_NAME"), video_object_key)
        logger.info(f"Video uploaded successfully to S3: {video_object_key}")

        os.unlink(video_path)

        update_status(lecture_id, "VIDEO_DOWNLOADED")
        send_to_queue(lecture_id, video_object_key)
        
        logger.info(f"Sent message to next queue for lecture {lecture_id}.")
        logger.info(f"Lecture {lecture_id} video download completed successfully")

    except Exception as e:
        logger.error(f"Lecture {lecture_id} download processing error: {str(e)}")
        update_status(lecture_id, "ERROR", error=str(e))
        raise

# ====== TRIGGER ENTRYPOINT ======
def handler(event, context):
    logger.info(f"DownloadVideoFunction triggered with event: {event}")
    initialize_clients()

    for message in event.get("messages", []):
        body = message["details"]["message"]["body"]
        logger.info(f"Processing download message body: {body}")
        process_download_video(body)
    return {"status": "ok"}
