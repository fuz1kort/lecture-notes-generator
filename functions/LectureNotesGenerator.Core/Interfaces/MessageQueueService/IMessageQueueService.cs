namespace LectureNotesGenerator.Core.Interfaces.MessageQueueService;

/// <summary>
/// Интерфейс для сервиса взаимодействия с шиной сообщений.
/// Определяет контракт для отправки сообщений в очередь на асинхронную обработку заданий по генерации конспектов.
/// </summary>
public interface IMessageQueueService
{
    /// <summary>
    /// Отправляет сообщение в очередь с указанным идентификатором лекции для асинхронной обработки.
    /// </summary>
    /// <param name="lectureId">Уникальный идентификатор лекции, которую нужно поставить в очередь на обработку.</param>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    Task SendMessageAsync(Guid lectureId, CancellationToken cancellationToken = default);
}