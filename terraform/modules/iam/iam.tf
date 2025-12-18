terraform {
  required_version = ">= 1.3.0"

  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = "~> 0.130"
    }
  }
}

# === Service accounts ===

resource "yandex_iam_service_account" "api_gw_sa" {
  name = var.api_gw_sa_name
}

resource "yandex_iam_service_account" "trigger_sa" {
  name = var.trigger_sa_name
}

resource "yandex_iam_service_account" "webapi_func_sa" {
  name = var.webapi_func_sa_name
}

resource "yandex_iam_service_account" "worker_func_sa" {
  name = var.worker_func_sa_name
}

# === API Gateway roles ===

resource "yandex_resourcemanager_folder_iam_member" "api_gw_webapi_invoker_role" {
  folder_id = var.folder_id
  role      = "functions.functionInvoker"
  member    = "serviceAccount:${yandex_iam_service_account.api_gw_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "api_gw_storage_reader_role" {
  folder_id = var.folder_id
  role      = "storage.viewer"
  member    = "serviceAccount:${yandex_iam_service_account.api_gw_sa.id}"
}

# === Trigger roles ===

resource "yandex_resourcemanager_folder_iam_member" "trigger_mq_reader_role" {
  folder_id = var.folder_id
  role      = "ymq.reader"
  member    = "serviceAccount:${yandex_iam_service_account.trigger_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "trigger_worker_func_invoker_role" {
  folder_id = var.folder_id
  role      = "functions.functionInvoker"
  member    = "serviceAccount:${yandex_iam_service_account.trigger_sa.id}"
}

# === WebApi Func roles ===

resource "yandex_resourcemanager_folder_iam_member" "webapi_mq_admin_role" {
  folder_id = var.folder_id
  role      = "ymq.admin"
  member    = "serviceAccount:${yandex_iam_service_account.webapi_func_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "webapi_func_ydb_editor_role" {
  folder_id = var.folder_id
  role      = "ydb.editor"
  member    = "serviceAccount:${yandex_iam_service_account.webapi_func_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "webapi_func_log_writer_role" {
  folder_id = var.folder_id
  role      = "logging.writer"
  member    = "serviceAccount:${yandex_iam_service_account.webapi_func_sa.id}"
}

# === Worker Func roles ===

resource "yandex_resourcemanager_folder_iam_member" "worker_mq_admin_role" {
  folder_id = var.folder_id
  role      = "ymq.admin"
  member    = "serviceAccount:${yandex_iam_service_account.worker_func_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "worker_func_storage_uploader_role" {
  folder_id = var.folder_id
  role      = "storage.uploader"
  member    = "serviceAccount:${yandex_iam_service_account.worker_func_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "worker_func_ydb_editor_role" {
  folder_id = var.folder_id
  role      = "ydb.editor"
  member    = "serviceAccount:${yandex_iam_service_account.worker_func_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "worker_func_speechkit_user_role" {
  folder_id = var.folder_id
  role      = "ai.speechkit-stt.user"
  member    = "serviceAccount:${yandex_iam_service_account.worker_func_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "worker_func_gpt_user_role" {
  folder_id = var.folder_id
  role      = "ai.languageModels.user"
  member    = "serviceAccount:${yandex_iam_service_account.worker_func_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "worker_func_log_writer_role" {
  folder_id = var.folder_id
  role      = "logging.writer"
  member    = "serviceAccount:${yandex_iam_service_account.webapi_func_sa.id}"
}

# === WebApi Func Keys ===

resource "yandex_iam_service_account_static_access_key" "webapi_aws_key" {
  service_account_id = yandex_iam_service_account.webapi_func_sa.id
}

# === Worker Func Keys ===

resource "yandex_iam_service_account_static_access_key" "worker_aws_key" {
  service_account_id = yandex_iam_service_account.worker_func_sa.id
}

resource "yandex_iam_service_account_api_key" "worker_api_key" {
  service_account_id = yandex_iam_service_account.worker_func_sa.id
}