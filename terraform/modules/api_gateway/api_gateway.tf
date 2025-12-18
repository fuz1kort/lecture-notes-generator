terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

resource "yandex_api_gateway" "api_gateway" {
  name              = var.api_gw_name
  execution_timeout = "5"

  spec = templatefile(var.path,
    {
      bucket_name       = var.bucket_name
      api_gw_sa = var.api_gw_sa_id
      webapi_func_id    = var.func_id
  })
}
