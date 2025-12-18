import os
import uuid
from datetime import datetime, timezone
import boto3
import ydb
import urllib.parse

# ====== LOGGER ======
import logging
from pythonjsonlogger import jsonlogger

class YcLoggingFormatter(jsonlogger.JsonFormatter):
    def add_fields(self, log_record, record, message_dict):
        super(YcLoggingFormatter, self).add_fields(log_record, record, message_dict)
        log_record['logger'] = record.name 
        log_record['level'] = str.replace(str.replace(record.levelname, "WARNING", "WARN"), "CRITICAL", "FATAL")

logHandler = logging.StreamHandler()
logHandler.setFormatter(YcLoggingFormatter('%(message)s %(level)s %(logger)s'))

logger = logging.getLogger('WebapiLogger')
logger.propagate = False
logger.addHandler(logHandler)
logger.setLevel(logging.INFO)

# ====== GLOBALS ======
driver = None
sqs = None
pool = None
table_name = None
queue_url = None

# ====== CLIENTS ======
def initialize_clients():
    global sqs, driver, pool, table_name, queue_url

    try:
        access_key = os.getenv("AWS_ACCESS_KEY_ID")
        secret_key = os.getenv("AWS_SECRET_ACCESS_KEY")
        queue_url = os.getenv("MQ_URL")
    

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
def insert_lecture(lecture_id, title, video_url):
    logger.info(f"Inserting lecture: {lecture_id}, title: {title}")

    query = f"""
    DECLARE $id AS Utf8;
    DECLARE $title AS Utf8;
    DECLARE $url AS Utf8;
    DECLARE $status AS Utf8;
    DECLARE $created as Timestamp;

    INSERT INTO `{table_name}` (id, title, video_url, status, created_at)
    VALUES ($id, $title, $url, $status, $created);
    """
    try:
        pool.retry_operation_sync(
            lambda s: s.transaction().execute(
                s.prepare(query),
                {
                    "$id": lecture_id,
                    "$title": title,
                    "$url": video_url,
                    "$status": "QUEUED",
                    "$created": datetime.now()
                },
                commit_tx=True,
            )
        )
        logger.info(f"Lecture {lecture_id} inserted successfully")
    except Exception as e:
        logger.exception(f"Failed to insert lecture {lecture_id}")

def send_to_queue(lecture_id):
    logger.info(f"Sending lecture {lecture_id} to queue")
    try:
        sqs.send_message(
            QueueUrl=queue_url,
            MessageBody=lecture_id,
        )
        logger.info(f"Lecture {lecture_id} sent to queue successfully")
    except Exception as e:
        logger.exception(f"Failed to send lecture {lecture_id} to queue")

def get_lectures():
    logger.info("Fetching lectures from YDB")
    query = f"""
    SELECT id, title, video_url, status, error_message, pdf_object_key, created_at
    FROM `{table_name}`
    ORDER BY created_at DESC;
    """
    try:
        result = pool.retry_operation_sync(lambda s: s.transaction().execute(s.prepare(query)))
        lectures = [dict(r) for r in result[0].rows]
        logger.info(f"Fetched {len(lectures)} lectures")
        return lectures
    except Exception as e:
        logger.exception("Failed to fetch lectures")
        return []
    
def format_datetime(value):
    if not value:
        return "-"

    try:
        if isinstance(value, int):
            dt = datetime.fromtimestamp(value / 1_000_000, tz=timezone.utc)
            return dt.strftime("%d.%m.%Y %H:%M")

        if isinstance(value, str):
            dt = datetime.fromisoformat(value.replace("Z", "+00:00"))
            return dt.strftime("%d.%m.%Y %H:%M")

        return str(value)

    except Exception as e:
        return f"INVALID_DATE ({value})"

def render_create_lecture_form():
    return """
    <!DOCTYPE html>
    <html>
    <head>
      <title>Create Lecture Note</title>
    </head>
    <body>
      <h1>Create New Lecture Note</h1>
      <form action="/lectures" method="post">
        <label>Lecture Title:</label><br>
        <input type="text" name="title" required><br>
        <label>Video URL:</label><br>
        <input type="url" name="video_url" required><br><br>
        <input type="submit" value="Create Note">
      </form>
      <br>
      <a href="/lectures">View All Tasks</a>
    </body>
    </html>
    """

def render_list_lectures(lectures):
    lectures_html = ""
    for lecture in lectures:
        pdf_link_html = f'<a href="/pdf/{lecture["pdf_object_key"]}" target="_blank">Download PDF</a>' if lecture.get('pdf_object_key') else '-'
        
        lectures_html += f"""
        <tr>
            <td>{lecture['title']}</td>
            <td>{lecture['id']}</td>
            <td><a href="{lecture['video_url']}" target="_blank">Video</a></td>
            <td>{lecture['status']}</td>
            <td>{format_datetime(lecture['created_at'])}</td>
            <td>{pdf_link_html}</td>
            <td>{lecture.get('error_message') or '-'}</td>
        </tr>
        """
    return f"""
    <!DOCTYPE html>
    <html>
    <head>
      <title>Lecture Notes</title>
    </head>
    <body>
      <h1>All Lecture Notes</h1>
      <table border="1">
        <tr>
          <th>Title</th>
          <th>ID</th>
          <th>Video URL</th>
          <th>Status</th>
          <th>Created At</th>
          <th>PDF</th>
          <th>Error</th>
        </tr>
        {lectures_html}
      </table>
      <br>
      <a href="/">Create New Note</a>
    </body>
    </html>
    """

# ====== ROUTE HANDLERS ======
def handle_get_root():
    logger.info("Handling GET /")
    return {
        'statusCode': 200,
        'headers': {
            'Content-Type': 'text/html; charset=utf-8'
        },
        'body': render_create_lecture_form()
    }

def handle_post_lectures(event):
    logger.info("Handling POST /lectures")
    try:
        body = event.get('body', '')
        if event.get('isBase64Encoded', False):
            import base64
            body = base64.b64decode(body).decode('utf-8')
        
        pairs = body.split('&')
        form_data = {}
        for pair in pairs:
            key_val = pair.split('=', 1)
            if len(key_val) == 2:
                key = key_val[0]
                val = key_val[1]
                val = urllib.parse.unquote_plus(val)
                form_data[key] = val
            elif len(key_val) == 1 and key_val[0]:
                form_data[key_val[0]] = ''

        title = form_data.get('title', '')
        video_url = form_data.get('video_url', '')

        logger.info(f"Decoded title: {title!r}, video_url: {video_url!r}")

        if not title or not video_url:
            logger.warning("Missing title or video_url in form data")
            return {
                'statusCode': 400,
                'body': 'Title and Video URL are required'
            }

        lecture_id = str(uuid.uuid4())
        insert_lecture(lecture_id, title, video_url)
        send_to_queue(lecture_id)

        return {
            'statusCode': 303,
            'headers': {
                'Location': '/lectures'
            },
            'body': ''
        }
    except Exception as e:
        logger.exception("Error in POST /lectures")
        return {
            'statusCode': 500,
            'body': f'Internal Server Error: {str(e)}'
        }

def handle_get_lectures():
    logger.info("Handling GET /lectures")
    try:
        lectures = get_lectures()
        html_content = render_list_lectures(lectures)
        return {
            'statusCode': 200,
            'headers': {
                'Content-Type': 'text/html; charset=utf-8'
            },
            'body': html_content
        }
    except Exception as e:
        logger.exception("Error in GET /lectures")
        return {
            'statusCode': 500,
            'body': f'Internal Server Error: {str(e)}'
        }

# ====== MAIN CLOUD FUNCTION HANDLER ======
def handler(event, context):
    logger.info(f"Function triggered with event: {event}")
    
    initialize_clients()

    http_method = event.get('httpMethod')
    path = event.get('path')

    logger.info(f"Processing {http_method} {path}")

    if http_method == 'GET':
        if path == '/':
            return handle_get_root()
        elif path == '/lectures':
            return handle_get_lectures()
        else:
            return {
                'statusCode': 404,
                'body': 'Not Found'
            }
    elif http_method == 'POST':
        if path == '/lectures':
            return handle_post_lectures(event)
        else:
            return {
                'statusCode': 404,
                'body': 'Not Found'
            }
    else:
        return {
            'statusCode': 405,
            'body': f'Method Not Allowed: {event}'
        }