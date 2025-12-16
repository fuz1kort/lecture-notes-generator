using LectureNotesGenerator.Core.Interfaces.MessageQueueService;
using LectureNotesGenerator.Shared.Messages;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace LectureNotesGenerator.Infrastructure.Services.MessageQueueService;

/// <summary>
/// Сервис для взаимодействия с шиной сообщений.
/// </summary>
public class MessageQueueService(ISendEndpointProvider sendEndpointProvider, ILogger<MessageQueueService> logger)
    : IMessageQueueService
{
    /// <summary>
    /// Имя очереди для обработки заданий на генерацию конспектов, полученное из переменной окружения LECTURE_QUEUE.
    /// </summary>
    private readonly string _queueName = Environment.GetEnvironmentVariable("LECTURE_QUEUE") ??
                                         throw new InvalidOperationException("LECTURE_QUEUE is not set");

    /// <summary>
    /// Отправляет сообщение в очередь с указанным идентификатором лекции для асинхронной обработки.
    /// </summary>
    /// <param name="lectureId">Уникальный идентификатор лекции, которую нужно поставить в очередь на обработку.</param>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    public async Task SendMessageAsync(Guid lectureId, CancellationToken cancellationToken = default)
    {
        var endpoint = await sendEndpointProvider.GetSendEndpoint(new Uri($"queue:{_queueName}"));

        await endpoint.Send(new ProcessLecture { LectureId = lectureId }, cancellationToken);

        logger.LogInformation("Sent lecture {LectureId} to queue", lectureId);
    }
}