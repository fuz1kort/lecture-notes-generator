using LectureNotesGenerator.Core.Interfaces.AudioExtractionService;
using LectureNotesGenerator.Core.Interfaces.PdfGenerationService;
using LectureNotesGenerator.Core.Interfaces.SpeechToTextService;
using LectureNotesGenerator.Core.Interfaces.SummaryGenerationService;
using LectureNotesGenerator.Core.Interfaces.VideoDownloadService;
using LectureNotesGenerator.Core.Interfaces.VideoProcessingService;
using LectureNotesGenerator.Data;
using LectureNotesGenerator.Data.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LectureNotesGenerator.Infrastructure.Services.VideoProcessingService;

/// <inheritdoc cref="IVideoProcessingService"/>
public class VideoProcessingService(
    LectureDbContext dbContext,
    IVideoDownloadService videoDownloadService,
    IAudioExtractionService audioExtractionService,
    ISpeechToTextService speechToTextService,
    ISummaryGenerationService summaryGenerationService,
    IPdfGenerationService pdfGenerationService,
    ILogger<VideoProcessingService> logger)
    : IVideoProcessingService
{
    public async Task<LectureStatus> ProcessLectureAsync(Guid lectureId, string videoUrl, string title,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Received lecture {LectureId} for processing", lectureId);

        var lecture = await dbContext.Lectures.FirstOrDefaultAsync(l => l.Id == lectureId, cancellationToken);
        if (lecture == null)
        {
            logger.LogWarning("Lecture {LectureId} not found", lectureId);
            return LectureStatus.Error;
        }

        try
        {
            lecture.Status = LectureStatus.InProgress;
            await dbContext.SaveChangesAsync(cancellationToken);

            if (!await videoDownloadService.ValidateVideoUrlAsync(videoUrl, cancellationToken))
            {
                lecture.Status = LectureStatus.Error;
                lecture.ErrorMessage = "Invalid video URL";
                await dbContext.SaveChangesAsync(cancellationToken);
                return LectureStatus.Error;
            }

            var videoPath = await videoDownloadService.DownloadVideoAsync(videoUrl, lectureId, cancellationToken);

            var audioPath = await audioExtractionService.ExtractAudioAsync(videoPath);
            var transcript = await speechToTextService.ConvertAudioToTextAsync(audioPath, cancellationToken);

            var summary = await summaryGenerationService.GenerateSummaryAsync(transcript, cancellationToken);

            var pdfUrl = await pdfGenerationService.GeneratePdfAsync(summary, title, cancellationToken);

            lecture.Status = LectureStatus.Done;
            lecture.PdfUrl = pdfUrl;
            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Lecture {LectureId} processed successfully", lectureId);
            return LectureStatus.Done;
        }
        catch (Exception ex)
        {
            lecture.Status = LectureStatus.Error;
            lecture.ErrorMessage = ex.Message;
            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogError(ex, "Error processing lecture {LectureId}", lectureId);
            return LectureStatus.Error;
        }
    }
}