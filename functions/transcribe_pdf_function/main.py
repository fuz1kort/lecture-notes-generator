import os
import tempfile
import ydb
import boto3
import json
import logging
from pythonjsonlogger import jsonlogger
from fpdf import FPDF
from speechkit import model_repository, configure_credentials, creds
from speechkit.stt import AudioProcessingType
import openai

# ====== LOGGER ======
class YcLoggingFormatter(jsonlogger.JsonFormatter):
    def add_fields(self, log_record, record, message_dict):
        super(YcLoggingFormatter, self).add_fields(log_record, record, message_dict)
        log_record['logger'] = record.name
        log_record['level'] = str.replace(str.replace(record.levelname, "WARNING", "WARN"), "CRITICAL", "FATAL")

logHandler = logging.StreamHandler()
logHandler.setFormatter(YcLoggingFormatter('%(message)s %(level)s %(logger)s'))

logger = logging.getLogger('TranscribePDFServiceLogger')
logger.propagate = False
logger.addHandler(logHandler)
logger.setLevel(logging.INFO)

# ====== GLOBALS ======
s3_client = None
driver = None
pool = None
table_name = None
openai_client = None

YANDEX_CLOUD_FOLDER = os.getenv("YANDEX_CLOUD_FOLDER")

# ====== CLIENTS ======
def initialize_clients():
    global s3_client, driver, pool, table_name, openai_client
    logger.info("Initializing clients for TranscribePDFService...")

    try:
        if s3_client is None:
            s3_client = boto3.client(
                service_name='s3',
                endpoint_url='https://storage.yandexcloud.net',
                aws_access_key_id=os.getenv("AWS_ACCESS_KEY_ID"),
                aws_secret_access_key=os.getenv("AWS_SECRET_ACCESS_KEY"),
            )
            logger.info("S3 client initialized")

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

        if openai_client is None:
            logger.info("Creating OpenAI/Yandex GPT client")
            openai_client = openai.OpenAI(
                api_key=os.getenv("YANDEX_API_KEY"),
                base_url="https://llm.api.cloud.yandex.net/v1",
                project=YANDEX_CLOUD_FOLDER
            )
        logger.info("Clients initialized successfully for TranscribePDFService")

    except Exception as e:
        logger.exception(f"Failed to initialize clients: {e}")

# ====== HELPERS ======
def update_status(lecture_id, status, error=None, pdf_key=None):
    query = f"""
    DECLARE $id AS Utf8;
    DECLARE $status AS Utf8;
    DECLARE $error AS Utf8?;
    DECLARE $pdf AS Utf8?;

    UPDATE `{table_name}`
    SET status = $status,
        error_message = $error,
        pdf_object_key = $pdf
    WHERE id = $id;
    """
    logger.info(f"Lecture {lecture_id}: updating status to {status}")
    pool.retry_operation_sync(
        lambda s: s.transaction().execute(
            s.prepare(query),
            {
                "$id": lecture_id,
                "$status": status,
                "$error": error,
                "$pdf": pdf_key,
            },
            commit_tx=True,
        )
    )

def recognize_audio(audio_path):
    logger.info(f"Recognizing audio: {audio_path}")
    configure_credentials(
        yandex_credentials=creds.YandexCredentials(api_key=os.getenv("YANDEX_API_KEY"))
    )
    model = model_repository.recognition_model()
    model.model = 'general'
    model.language = 'ru-RU'
    model.audio_processing_type = AudioProcessingType.Full

    result = model.transcribe_file(audio_path)
    full_text = []
    for res in result:
        if res.has_utterances():
            for u in res.utterances:
                full_text.append(u.text)
        else:
            full_text.append(res.normalized_text)
    transcript = "\n".join(full_text)
    logger.info(f"Audio recognition completed, transcript length={len(transcript)} characters")
    return transcript

def generate_pdf(title, text, path):
    logger.info(f"Generating PDF at {path}")

    pdf = FPDF(orientation="P", format="A4")
    pdf.add_page()
    pdf.set_auto_page_break(auto=True, margin=15)

    pdf.add_font('DejaVu', '', 'DejaVuSansCondensed.ttf', uni=True)

    page_width = pdf.w - pdf.l_margin - pdf.r_margin

    pdf.set_font('DejaVu', '', 14)
    pdf.multi_cell(page_width, 10, title)
    pdf.ln(5)

    pdf.set_font('DejaVu', '', 10)
    for paragraph in text.split("\n\n"):
        lines = paragraph.splitlines()
        for line in lines:
            if not line.strip():
                pdf.ln(8)
                continue
            pdf.set_x(pdf.l_margin)
            pdf.multi_cell(page_width, 8, line)
        pdf.ln(4)

    pdf.output(path)
    logger.info(f"PDF generated at {path}")


# ====== CORE LOGIC ======
def process_transcribe_and_pdf(lecture_id: str, audio_object_key: str):
    try:
        update_status(lecture_id, "TRANSCRIBING")

        if not audio_object_key:
            raise ValueError(f"No audio_object_key provided for lecture {lecture_id}")

        query = f"""
        DECLARE $id AS Utf8;
        SELECT title
        FROM `{table_name}`
        WHERE id = $id;
        """
        logger.info(f"Lecture {lecture_id}: fetching title for PDF generation")
        result = pool.retry_operation_sync(
            lambda s: s.transaction().execute(
                s.prepare(query),
                {
                    "$id": lecture_id
                }
            )
        )
        if not result[0].rows:
            raise RuntimeError(f"Lecture {lecture_id} not found for PDF generation")
        title = result[0].rows[0]["title"]

        with tempfile.TemporaryDirectory() as tmp:
            audio_path = f"{tmp}/audio.wav"
            pdf_path = f"{tmp}/result.pdf"

            logger.info(f"Downloading audio from S3: {audio_object_key}")
            s3_client.download_file(os.getenv("BUCKET_NAME"), audio_object_key, audio_path)

            if not os.path.exists(audio_path):
                logger.error(f"Downloaded audio file not found: {audio_path}")
                raise FileNotFoundError(audio_path)

            transcript_text = recognize_audio(audio_path)
            if not transcript_text:
                logger.warning("Transcript is empty")

            logger.info(f"Generating lecture summary using Yandex GPT")
            response = openai_client.chat.completions.create(
                model=f"gpt://{YANDEX_CLOUD_FOLDER}/yandexgpt/latest",
                messages=[{"role": "user", "content": f"Сделай конспект лекции для PDF файла:\n{transcript_text}"}]
            )
            summary_text = response.choices[0].message.content
            logger.info(f"Lecture summary generated, length={len(summary_text)} characters")

            generate_pdf(title, summary_text, pdf_path)

            pdf_object_key = f"{lecture_id}.pdf"
            logger.info(f"Uploading PDF to S3: {pdf_object_key}")
            s3_client.upload_file(pdf_path, os.getenv("BUCKET_NAME"), f"pdf/{pdf_object_key}")
            logger.info(f"PDF uploaded successfully to S3: {pdf_object_key}")

        update_status(lecture_id, "DONE", pdf_key=pdf_object_key)

        logger.info(f"Lecture {lecture_id} transcription and PDF generation completed successfully")

    except Exception as e:
        logger.error(f"Lecture {lecture_id} transcription/PDF processing error: {str(e)}")
        update_status(lecture_id, "ERROR", error=str(e))
        raise

# ====== TRIGGER ENTRYPOINT ======
def handler(event, context):
    logger.info(f"TranscribePDFFunction triggered with event: {event}")
    initialize_clients()

    for message in event.get("messages", []):
        body = message["details"]["message"]["body"]
        logger.info(f"Processing transcription/PDF message body: {body}")
        try:
            parsed_message = json.loads(body)
            lecture_id = parsed_message["lecture_id"]
            audio_object_key = parsed_message["audio_object_key"]
        except (json.JSONDecodeError, KeyError) as e:
            logger.error(f"Failed to parse message body '{body}': {e}")
            raise RuntimeError(f"Invalid message format: {e}")

        process_transcribe_and_pdf(lecture_id, audio_object_key)
    return {"status": "ok"}
