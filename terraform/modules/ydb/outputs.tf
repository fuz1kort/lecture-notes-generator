output "lecture_database_path" {
  value = yandex_ydb_database_serverless.lecture_metadata_db.database_path
}

output "lecture_table_name" {
  value = yandex_ydb_table.lecture_table.path
}

output "lecture_ydb_endpoint" {
  value = yandex_ydb_database_serverless.lecture_metadata_db.ydb_full_endpoint
}