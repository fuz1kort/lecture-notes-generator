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

  folder_id       = var.folder_id
  api_gw_sa_name  = "${var.prefix}-lecture-api-gw-sa"
  trigger_sa_name = "${var.prefix}-lecture-trigger-sa"
  func_sa_name    = "${var.prefix}-lecture-func-sa"


}

module "mq" {
  source = "./modules/mq"

  mq_name            = "${var.prefix}-lectures-mq"
  service_account_id = module.iam.lecture_api_gw_sa_id
}

module "storage" {
  source = "./modules/storage"

  bucket_name = "${var.prefix}-lectures-storage"
}

module "ydb" {
  source = "./modules/ydb"

  db_name    = "${var.prefix}-lectures-db"
  table_name = "${var.prefix}-lectures"
}

module "functions" {
  source = "./modules/functions"

  function_name = "${var.prefix}-lectures-function"
  zip_path      = "../../../functions/function.zip"

  bucket_name    = module.storage.lecture_bucket_name
  ydb_endpoint   = module.ydb.lecture_ydb_endpoint
  ydb_database   = module.ydb.lecture_database_path
  ydb_table_name = module.ydb.lecture_table_name

  function_sa_id = module.iam.lecture_func_sa_id
  trigger_sa_id  = module.iam.lecture_trigger_sa_id
  trigger_name   = "${var.prefix}-lectures-trigger"
  mq_arn         = module.mq.lectures_mq_arn
}

module "api_gateway" {
  source = "./modules/api_gateway"

  folder_id    = var.folder_id
  bucket_name  = module.storage.lecture_bucket_name
  api_gw_sa_id = module.iam.lecture_api_gw_sa_id
  func_id      = module.functions.lecture_func_id
  mq_url       = module.mq.lectures_mq_arn
  database     = module.ydb.lecture_ydb_endpoint
  table_name   = module.ydb.lecture_table_name
  api_gw_name  = "${var.prefix}-lecture-gw"
}
