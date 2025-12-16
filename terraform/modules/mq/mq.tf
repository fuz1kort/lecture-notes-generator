terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_iam_service_account_static_access_key" "api_gw_static_key" {
  service_account_id = var.service_account_id
}

resource "yandex_message_queue" "lectures_mq" {
  name                        = var.mq_name
  visibility_timeout_seconds  = 600
  receive_wait_time_seconds   = 20
  message_retention_seconds   = 1209600
  access_key                  = yandex_iam_service_account_static_access_key.api_gw_static_key.access_key
  secret_key                  = yandex_iam_service_account_static_access_key.api_gw_static_key.secret_key
}