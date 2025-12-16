output "lecture_api_gw_sa_id" {
  value = yandex_iam_service_account.lecture_api_gw_sa.id
}

output "lecture_trigger_sa_id" {
  value = yandex_iam_service_account.lecture_trigger_sa.id
}

output "lecture_func_sa_id" {
  value = yandex_iam_service_account.lecture_func_sa.id
}