output "create_to_download_mq_id" {
  value = yandex_message_queue.create_to_download_mq.id
}

output "create_to_download_mq_arn" {
  value = yandex_message_queue.create_to_download_mq.arn
}

output "download_to_extract_mq_id" {
  value = yandex_message_queue.download_to_extract_mq.id
}

output "download_to_extract_mq_arn" {
  value = yandex_message_queue.download_to_extract_mq.arn
}

output "extract_to_pdf_queue_mq_id" {
  value = yandex_message_queue.extract_to_pdf_mq.id
}

output "extract_to_pdf_queue_mq_arn" {
  value = yandex_message_queue.extract_to_pdf_mq.arn
}