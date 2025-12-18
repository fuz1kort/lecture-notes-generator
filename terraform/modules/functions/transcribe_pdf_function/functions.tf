terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_function" "transcribe_pdf_function" {
  name               = var.function_name
  user_hash          = "v1.11"
  memory             = "256"
  runtime            = "python312"
  entrypoint         = var.function_entrypoint
  service_account_id = var.function_sa_id
  execution_timeout  = "60"
  tags               = ["latest"]

  environment = {
    BUCKET_NAME           = var.bucket_name
    YDB_ENDPOINT          = var.ydb_endpoint
    YDB_DATABASE          = var.ydb_database
    YDB_TABLE_NAME        = var.ydb_table_name
    AWS_ACCESS_KEY_ID     = var.aws_access_key_id
    AWS_SECRET_ACCESS_KEY = var.aws_secret_access_key
    YANDEX_API_KEY        = var.api_key
    YANDEX_CLOUD_FOLDER   = var.folder_id
  }

  log_options {
    log_group_id = var.logging_group_id
    min_level    = "INFO"
  }

  content {
    zip_filename = var.function_zip_path
  }
}

resource "yandex_function_trigger" "transcribe_pdf_trigger" {
  name = var.trigger_name

  function {
    id                 = yandex_function.transcribe_pdf_function.id
    service_account_id = var.trigger_sa_id
  }

  message_queue {
    queue_id           = var.mq_source_arn
    service_account_id = var.trigger_sa_id
    batch_size         = 1
    batch_cutoff       = 10
  }
}
