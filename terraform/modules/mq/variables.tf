variable "mq_name_prefix" {
  type = string
}

variable "service_account_id" {
  type = string
}

variable "webapi_aws_access_key_id" {
  type      = string
  sensitive = true
}

variable "webapi_aws_secret_access_key" {
  type      = string
  sensitive = true
}

variable "worker_aws_access_key_id" {
  type      = string
  sensitive = true
}

variable "worker_aws_secret_access_key" {
  type      = string
  sensitive = true
}

variable "webapi_mq_admin_role" {
  type = any
}

variable "worker_mq_admin_role" {
  type = any
}
