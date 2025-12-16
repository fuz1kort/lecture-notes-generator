// Workers/Consumers/ProcessLectureConsumer.cs

using LectureNotesGenerator.Core.Interfaces.VideoProcessingService;
using LectureNotesGenerator.Data;
using LectureNotesGenerator.Shared.Messages;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace LectureNotesGenerator.Worker.Consumers;

/// <summary>
/// Потребитель сообщений MassTransit, который запускает процесс обработки лекции.
/// </summary>
// ReSharper disable once ClassNeverInstantiated.Global
public class ProcessLectureConsumer(
    LectureDbContext dbContext,
    IVideoProcessingService videoProcessingService,
    ILogger<ProcessLectureConsumer> logger)
    : IConsumer<ProcessLecture>
{
    /// <summary>
    /// Обрабатывает входящее сообщение <see cref="ProcessLecture"/>.
    /// </summary>
    /// <param name="context">Контекст сообщения MassTransit.</param>
    public async Task Consume(ConsumeContext<ProcessLecture> context)
    {
        var lectureId = context.Message.LectureId;
        var lecture = await dbContext.Lectures.FirstOrDefaultAsync(l => l.Id == lectureId, context.CancellationToken);
        if (lecture == null)
        {
            logger.LogWarning("Lecture {LectureId} not found", lectureId);
            return;
        }

        logger.LogInformation("Received lecture {LectureId} for processing", lectureId);

        var finalStatus = await videoProcessingService.ProcessLectureAsync(
            lectureId,
            lecture.VideoUrl,
            lecture.Title,
            context.CancellationToken);

        logger.LogInformation("Lecture {LectureId} processing finished with status {FinalStatus}", lectureId, finalStatus);
    }
}