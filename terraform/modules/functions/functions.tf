terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_iam_service_account_static_access_key" "lecture_func_static_key" {
  service_account_id = var.function_sa_id
}

resource "yandex_function" "lecture_func" {
  name = var.function_name
  user_hash = "v1.0"
  runtime = "python312"
  entrypoint = "main.handler"
  memory = "128"
  execution_timeout = "60"
  service_account_id = var.function_sa_id

  environment = {
    BUCKET_NAME       = var.bucket_name
    YDB_ENDPOINT      = var.ydb_endpoint
    YDB_DATABASE      = var.ydb_database
    AWS_ACCESS_KEY_ID = yandex_iam_service_account_static_access_key.lecture_func_static_key.access_key
    AWS_SECRET_ACCESS_KEY = yandex_iam_service_account_static_access_key.lecture_func_static_key.secret_key
    YDB_TABLE_NAME    = var.ydb_table_name
  }

  content {
    zip_filename = "../../../functions/main.zip"
  }
}

resource "yandex_function_trigger" "lecture_trigger" {
  name        = var.trigger_name
  function {
    id                 = yandex_function.lecture_func.id
    service_account_id = var.trigger_sa_id
  }

  message_queue {
    queue_id           = var.mq_arn
    service_account_id = var.trigger_sa_id
    batch_size         = 1
    batch_cutoff       = 10
  }
}