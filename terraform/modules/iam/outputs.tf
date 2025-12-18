output "api_gw_sa_id" {
  value = yandex_iam_service_account.api_gw_sa.id
}

output "trigger_sa_id" {
  value = yandex_iam_service_account.trigger_sa.id
}

output "webapi_func_sa_id" {
  value = yandex_iam_service_account.webapi_func_sa.id
}

output "worker_func_sa_id" {
  value = yandex_iam_service_account.worker_func_sa.id
}

output "webapi_aws_access_key" {
  value = yandex_iam_service_account_static_access_key.webapi_aws_key.access_key
}

output "webapi_aws_secret_key" {
  value = yandex_iam_service_account_static_access_key.webapi_aws_key.secret_key
}

output "worker_aws_access_key" {
  value = yandex_iam_service_account_static_access_key.worker_aws_key.access_key
}

output "worker_aws_secret_key" {
  value = yandex_iam_service_account_static_access_key.worker_aws_key.secret_key
}

output "worker_api_key" {
  value = yandex_iam_service_account_api_key.worker_api_key.secret_key
}

output "webapi_mq_admin_role" {
  value = yandex_resourcemanager_folder_iam_member.webapi_mq_admin_role
}

output "worker_mq_admin_role" {
  value = yandex_resourcemanager_folder_iam_member.worker_mq_admin_role
}