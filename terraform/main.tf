terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

module "iam" {
  source = "./modules/iam"

  folder_id           = var.folder_id
  api_gw_sa_name      = "${var.prefix}-lecture-api-gw-sa"
  trigger_sa_name     = "${var.prefix}-lecture-trigger-sa"
  webapi_func_sa_name = "${var.prefix}-lecture-webapi-func-sa"
  worker_func_sa_name = "${var.prefix}-lecture-worker-func-sa"
}

module "logging" {
  source = "./modules/logging"

  logging_group_name = "${var.prefix}-lectures-logging-group"
  folder_id          = var.folder_id
}

module "mq" {
  source = "./modules/mq"

  mq_name_prefix               = "${var.prefix}-lectures"
  service_account_id           = module.iam.api_gw_sa_id
  webapi_aws_access_key_id     = module.iam.webapi_aws_access_key
  webapi_aws_secret_access_key = module.iam.webapi_aws_secret_key
  worker_aws_access_key_id     = module.iam.worker_aws_access_key
  worker_aws_secret_access_key = module.iam.worker_aws_secret_key
  webapi_mq_admin_role         = module.iam.webapi_mq_admin_role
  worker_mq_admin_role         = module.iam.worker_mq_admin_role
}

module "storage" {
  source = "./modules/storage"

  folder_id   = var.folder_id
  bucket_name = "${var.prefix}-lectures-storage"
}

module "ydb" {
  source = "./modules/ydb"

  db_name    = "${var.prefix}-lectures-db"
  table_name = "${var.prefix}-lectures"
}

module "download_video_function" {
  source = "./modules/functions/download_video_function"

  function_name         = "${var.prefix}-download-video-function"
  function_zip_path     = "../functions/download_video_function/main.zip"
  function_entrypoint   = "main.handler"
  bucket_name           = module.storage.bucket_name
  ydb_endpoint          = module.ydb.ydb_endpoint
  ydb_database          = module.ydb.ydb_database_path
  ydb_table_name        = module.ydb.ydb_table_name
  aws_access_key_id     = module.iam.worker_aws_access_key
  aws_secret_access_key = module.iam.worker_aws_secret_key
  function_sa_id        = module.iam.worker_func_sa_id
  trigger_sa_id         = module.iam.trigger_sa_id
  trigger_name          = "${var.prefix}-download-video-trigger"
  mq_source_arn         = module.mq.create_to_download_mq_arn
  mq_target_url         = module.mq.download_to_extract_mq_id
  logging_group_id      = module.logging.logging_group_id
}

module "extract_audio_function" {
  source = "./modules/functions/extract_audio_function"

  function_name         = "${var.prefix}-extract-audio-function"
  function_zip_path     = "../functions/extract_audio_function/main.zip"
  function_entrypoint   = "main.handler"
  bucket_name           = module.storage.bucket_name
  ydb_endpoint          = module.ydb.ydb_endpoint
  ydb_database          = module.ydb.ydb_database_path
  ydb_table_name        = module.ydb.ydb_table_name
  aws_access_key_id     = module.iam.worker_aws_access_key
  aws_secret_access_key = module.iam.worker_aws_secret_key
  function_sa_id        = module.iam.worker_func_sa_id
  trigger_sa_id         = module.iam.trigger_sa_id
  trigger_name          = "${var.prefix}-extract-audio-trigger"
  mq_source_arn         = module.mq.download_to_extract_mq_arn
  mq_target_url         = module.mq.extract_to_pdf_queue_mq_id
  logging_group_id      = module.logging.logging_group_id
}

module "transcribe_pdf_function" {
  source = "./modules/functions/transcribe_pdf_function"

  function_name         = "${var.prefix}-transcribe-pdf-function"
  function_zip_path     = "../functions/transcribe_pdf_function/main.zip"
  function_entrypoint   = "main.handler"
  bucket_name           = module.storage.bucket_name
  ydb_endpoint          = module.ydb.ydb_endpoint
  ydb_database          = module.ydb.ydb_database_path
  ydb_table_name        = module.ydb.ydb_table_name
  aws_access_key_id     = module.iam.worker_aws_access_key
  aws_secret_access_key = module.iam.worker_aws_secret_key
  api_key               = module.iam.worker_api_key
  function_sa_id        = module.iam.worker_func_sa_id
  trigger_sa_id         = module.iam.trigger_sa_id
  trigger_name          = "${var.prefix}-transcribe-pdf-trigger"
  mq_source_arn         = module.mq.extract_to_pdf_queue_mq_arn
  folder_id             = var.folder_id
  logging_group_id      = module.logging.logging_group_id
}

module "webapi_function" {
  source = "./modules/functions/webapi_function"

  function_name         = "${var.prefix}-lectures-webapi-function"
  zip_path              = "../functions/webapi/main.zip"
  function_entrypoint   = "main.handler"
  ydb_endpoint          = module.ydb.ydb_endpoint
  ydb_database          = module.ydb.ydb_database_path
  ydb_table_name        = module.ydb.ydb_table_name
  aws_access_key_id     = module.iam.webapi_aws_access_key
  aws_secret_access_key = module.iam.webapi_aws_secret_key
  mq_url                = module.mq.create_to_download_mq_id
  function_sa_id        = module.iam.webapi_func_sa_id
  logging_group_id      = module.logging.logging_group_id
}

module "api_gateway" {
  source = "./modules/api_gateway"

  path         = "./modules/api_gateway/spec.tftpl"
  bucket_name  = module.storage.bucket_name
  api_gw_sa_id = module.iam.api_gw_sa_id
  func_id      = module.webapi_function.webapi_func_id
  api_gw_name  = "${var.prefix}-lecture-api-gw"
}
