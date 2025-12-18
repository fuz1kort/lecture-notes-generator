variable "folder_id" {
  type        = string
}

variable "function_name" {
  type        = string
}

variable "function_entrypoint" {
  type        = string
}

variable "function_zip_path" {
  type        = string
}

variable "function_sa_id" {
  type        = string
}

variable "trigger_sa_id" {
  type        = string
}

variable "trigger_name" {
  type        = string
}

variable "bucket_name" {
  type        = string
}

variable "ydb_endpoint" {
  type        = string
}

variable "ydb_database" {
  type        = string
}

variable "ydb_table_name" {
  type        = string
}

variable "aws_access_key_id" {
  type        = string
  sensitive   = true
}

variable "aws_secret_access_key" {
  type        = string
  sensitive   = true
}

variable "api_key" {
  type        = string
  sensitive   = true
}

variable "mq_source_arn" {
  type        = string
}

variable "logging_group_id" {
  type = string
}