using LectureNotesGenerator.Core.Interfaces.VideoDownloadService;
using Microsoft.Extensions.Logging;
using YandexDisk.Client.Http;

namespace LectureNotesGenerator.Infrastructure.Services.VideoDownloadService;

/// <inheritdoc cref="IVideoDownloadService"/>
public class VideoDownloadService(ILogger<VideoDownloadService> logger) : IVideoDownloadService
{
    private static readonly HttpClient HttpClient = new();

    public async Task<bool> ValidateVideoUrlAsync(string url, CancellationToken cancellationToken)
    {
        var oauthToken = Environment.GetEnvironmentVariable("YANDEX_CLOUD_TOKEN") ??
                         throw new InvalidOperationException("YANDEX_CLOUD_TOKEN is not set");
        var diskApi = new DiskHttpApi(oauthToken);

        try
        {
            var link = await diskApi.Files.GetDownloadLinkAsync(url, cancellationToken);
            return !string.IsNullOrEmpty(link.Href) && Uri.IsWellFormedUriString(link.Href, UriKind.Absolute);
        }
        catch (YandexDisk.Client.YandexApiException)
        {
            return false;
        }
    }

    public async Task<string> DownloadVideoAsync(string url, Guid lectureId, CancellationToken cancellationToken)
    {
        logger.LogDebug("Starting download for lecture {LectureId}", lectureId);
        var downloadLink = await GetYandexDiskDownloadLinkAsync(url, cancellationToken);
        var filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.mp4");

        using var response = await HttpClient.GetAsync(downloadLink, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var fs = File.OpenWrite(filePath);
        await response.Content.CopyToAsync(fs, cancellationToken);

        logger.LogDebug("Video downloaded to {FilePath}", filePath);
        return filePath;
    }

    /// <summary>
    /// Получает прямую ссылку для скачивания файла с Яндекс Диска.
    /// </summary>
    /// <param name="url">Публичная ссылка на файл.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Прямая ссылка для скачивания.</returns>
    private static async Task<string> GetYandexDiskDownloadLinkAsync(string url, CancellationToken cancellationToken)
    {
        var oauthToken = Environment.GetEnvironmentVariable("YANDEX_CLOUD_TOKEN") ??
                         throw new InvalidOperationException("YANDEX_CLOUD_TOKEN is not set");
        var diskApi = new DiskHttpApi(oauthToken);
        var link = await diskApi.Files.GetDownloadLinkAsync(url, cancellationToken);
        return link.Href;
    }
}