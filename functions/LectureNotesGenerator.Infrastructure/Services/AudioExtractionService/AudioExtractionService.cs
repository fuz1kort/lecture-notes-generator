using FFMpegCore;
using LectureNotesGenerator.Core.Interfaces.AudioExtractionService;
using Microsoft.Extensions.Logging;

namespace LectureNotesGenerator.Infrastructure.Services.AudioExtractionService;

/// <inheritdoc cref="IAudioExtractionService"/>
public class AudioExtractionService(ILogger<AudioExtractionService> logger) : IAudioExtractionService
{
    public async Task<string> ExtractAudioAsync(string videoPath)
    {
        logger.LogDebug("Starting audio extraction from {VideoPath}", videoPath);
        var audioPath = Path.ChangeExtension(videoPath, ".wav");

        var success = await FFMpegArguments
            .FromFileInput(videoPath)
            .OutputToFile(audioPath, overwrite: true, options => options
                .WithCustomArgument("-vn") // отключаем видео
                .WithCustomArgument("-ac 1") // mono
                .WithCustomArgument("-ar 16000") // 16 kHz
                .WithCustomArgument("-acodec pcm_s16le") // PCM 16-bit LE
                .ForceFormat("wav"))
            .ProcessAsynchronously();

        if (!success)
        {
            throw new InvalidOperationException($"Failed to extract audio from video: {videoPath}");
        }

        logger.LogDebug("Audio extracted to {AudioPath}", audioPath);
        return audioPath;
    }
}