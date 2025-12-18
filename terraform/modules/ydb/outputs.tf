output "ydb_database_path" {
  value = yandex_ydb_database_serverless.lecture_metadata_db.database_path
}

output "ydb_table_name" {
  value = yandex_ydb_table.lecture_table.path
}

output "ydb_endpoint" {
  value = yandex_ydb_database_serverless.lecture_metadata_db.ydb_full_endpoint
}