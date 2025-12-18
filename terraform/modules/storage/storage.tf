terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_storage_bucket" "lecture_bucket" {
  bucket    = var.bucket_name
  folder_id = var.folder_id
  force_destroy = true

  lifecycle_rule {
    id      = "delete_after_24h"
    enabled = true
    abort_incomplete_multipart_upload_days = 1

    expiration {
      days = 1
    }
  }
}