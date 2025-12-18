terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_logging_group" "lecture_logging_group" {
  name             = var.logging_group_name
  folder_id        = var.folder_id
  retention_period = "5h"
}