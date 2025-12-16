terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_api_gateway" "lecture_api_gateway" {
  name              = var.api_gw_name
  execution_timeout = "5"
  spec = templatefile("spec.tftpl",
    {
      bucket_name  = var.bucket_name
      api_gw_sa_id = var.api_gw_sa_id
      func_id      = var.func_id
      folder_id    = var.folder_id
      mq_url       = var.mq_url
      database     = var.database
      table_name   = var.table_name
  })
}
