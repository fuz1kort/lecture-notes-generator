variable "function_name" {
  type = string
}

variable "function_entrypoint" {
  type = string
}

variable "function_sa_id" {
  type = string
}

variable "zip_path" {
  type = string
}

variable "ydb_endpoint" {
  type = string
}

variable "ydb_database" {
  type = string
}

variable "aws_access_key_id" {
  type      = string
  sensitive = true
}

variable "aws_secret_access_key" {
  type      = string
  sensitive = true
}

variable "ydb_table_name" {
  type = string
}

variable "mq_url" {
  type = string
}

variable "logging_group_id" {
  type = string
}
