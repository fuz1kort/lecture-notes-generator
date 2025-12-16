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

resource "yandex_iam_service_account" "lecture_api_gw_sa" {
  name = var.api_gw_sa_name
}

resource "yandex_iam_service_account" "lecture_trigger_sa" {
  name = var.trigger_sa_name
}

resource "yandex_iam_service_account" "lecture_func_sa" {
  name = var.func_sa_name
}

# === API Gateway roles ===

resource "yandex_resourcemanager_folder_iam_member" "lecture_api_mq_write_role" {
  folder_id = var.folder_id
  role      = "ymq.writer"
  member    = "serviceAccount:${yandex_iam_service_account.lecture_api_gw_sa.id}"
}

# resource "yandex_resourcemanager_folder_iam_member" "api_ydb_reader_role" {
#   folder_id = var.folder_id
#   role      = "ydb.viewer"
#   member    = "serviceAccount:${yandex_iam_service_account.api_gw_sa.id}"
# }

resource "yandex_resourcemanager_folder_iam_member" "lecture_api_storage_reader_role" {
  folder_id = var.folder_id
  role      = "storage.viewer"
  member    = "serviceAccount:${yandex_iam_service_account.lecture_api_gw_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "lecture_api_func_invoker_role" {
  folder_id = var.folder_id
  role      = "functions.functionInvoker"
  member    = "serviceAccount:${yandex_iam_service_account.lecture_api_gw_sa.id}"
}

# === Trigger roles ===

resource "yandex_resourcemanager_folder_iam_member" "lecture_trigger_mq_reader_role" {
  folder_id = var.folder_id
  role      = "ymq.reader"
  member    = "serviceAccount:${yandex_iam_service_account.lecture_trigger_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "lecture_trigger_func_invoker_role" {
  folder_id = var.folder_id
  role      = "functions.functionInvoker"
  member    = "serviceAccount:${yandex_iam_service_account.lecture_trigger_sa.id}"
}

# === Func roles ===

resource "yandex_resourcemanager_folder_iam_member" "lecture_func_storage_editor_role" {
  folder_id = var.folder_id
  role      = "storage.uploader"
  member    = "serviceAccount:${yandex_iam_service_account.lecture_func_sa.id}"
}

resource "yandex_resourcemanager_folder_iam_member" "lecture_func_ydb_editor_role" {
  folder_id = var.folder_id
  role      = "ydb.editor"
  member    = "serviceAccount:${yandex_iam_service_account.lecture_func_sa.id}"
}
