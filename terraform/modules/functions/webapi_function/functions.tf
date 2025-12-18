terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_function" "webapi_function" {
  name               = var.function_name
  user_hash          = "v1.09"
  memory             = "256"
  runtime            = "python312"
  entrypoint         = var.function_entrypoint
  service_account_id = var.function_sa_id
  execution_timeout  = "60"
  tags               = ["latest"]

  environment = {
    YDB_ENDPOINT          = var.ydb_endpoint
    YDB_DATABASE          = var.ydb_database
    YDB_TABLE_NAME        = var.ydb_table_name
    MQ_URL                = var.mq_url
    AWS_ACCESS_KEY_ID     = var.aws_access_key_id
    AWS_SECRET_ACCESS_KEY = var.aws_secret_access_key
  }

  log_options {
    log_group_id = var.logging_group_id
    min_level    = "INFO"
  }

  content {
    zip_filename = var.zip_path
  }
}
