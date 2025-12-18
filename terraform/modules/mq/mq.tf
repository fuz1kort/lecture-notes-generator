terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_message_queue" "create_to_download_mq" {
  name                       = "${var.mq_name_prefix}-create-to-download-mq"
  visibility_timeout_seconds = 120
  receive_wait_time_seconds  = 20
  message_retention_seconds  = 1209600
  access_key                 = var.webapi_aws_access_key_id
  secret_key                 = var.webapi_aws_secret_access_key

  depends_on = [
    var.webapi_mq_admin_role
  ]
}

resource "yandex_message_queue" "download_to_extract_mq" {
  name                       = "${var.mq_name_prefix}-download-to-extract-mq"
  visibility_timeout_seconds = 120
  receive_wait_time_seconds  = 20
  message_retention_seconds  = 1209600
  access_key                 = var.worker_aws_access_key_id
  secret_key                 = var.worker_aws_secret_access_key

  depends_on = [
    var.worker_mq_admin_role
  ]
}

resource "yandex_message_queue" "extract_to_pdf_mq" {
  name                       = "${var.mq_name_prefix}-extract-to-pdf-mq"
  visibility_timeout_seconds = 120
  receive_wait_time_seconds  = 20
  message_retention_seconds  = 1209600
  access_key                 = var.worker_aws_access_key_id
  secret_key                 = var.worker_aws_secret_access_key

  depends_on = [
    var.worker_mq_admin_role
  ]
}
