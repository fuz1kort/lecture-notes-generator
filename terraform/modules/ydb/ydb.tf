terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_ydb_database_serverless" "lecture_metadata_db" {
  name = var.db_name
  serverless_database {
    storage_size_limit = 1
  }
}

resource "yandex_ydb_table" "lecture_table" {
  path              = var.table_name
  connection_string = yandex_ydb_database_serverless.lecture_metadata_db.ydb_full_endpoint

  column {
    name = "id"
    type = "Utf8"
  }

  column {
    name     = "title"
    type     = "Utf8"
    not_null = true
  }

  column {
    name     = "video_url"
    type     = "Utf8"
    not_null = true
  }

  column {
    name     = "status"
    type     = "Utf8"
    not_null = true
  }

  column {
    name     = "created_at"
    type     = "Timestamp"
    not_null = true
  }

  column {
    name = "pdf_object_key"
    type = "Utf8"
  }

  column {
    name = "error_message"
    type = "Utf8"
  }

  primary_key = ["id"]
}
