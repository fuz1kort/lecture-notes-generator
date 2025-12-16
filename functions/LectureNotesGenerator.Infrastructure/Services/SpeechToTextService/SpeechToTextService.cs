using System.Text.Json;
using LectureNotesGenerator.Core.Interfaces.SpeechToTextService;
using Microsoft.Extensions.Logging;

namespace LectureNotesGenerator.Infrastructure.Services.SpeechToTextService;

/// <summary>
/// Реализация сервиса для преобразования аудио в текст с использованием Yandex SpeechKit.
/// </summary>
public class SpeechToTextService(ILogger<SpeechToTextService> logger) : ISpeechToTextService
{
    private static readonly HttpClient HttpClient = new();

    /// <inheritdoc />
    public async Task<string> ConvertAudioToTextAsync(string audioPath, CancellationToken cancellationToken)
    {
        var apiKey = Environment.GetEnvironmentVariable("YANDEX_API_KEY")
                     ?? throw new InvalidOperationException("YANDEX_API_KEY is not set");

        var folderId = Environment.GetEnvironmentVariable("YANDEX_FOLDER_ID")
                       ?? throw new InvalidOperationException("YANDEX_FOLDER_ID is not set");

        HttpClient.DefaultRequestHeaders.Clear(); // На всякий случай очищаем перед установкой
        HttpClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Api-Key", apiKey);

        var audioBytes = await File.ReadAllBytesAsync(audioPath, cancellationToken);
        var requestJson = new
        {
            config = new
            {
                specification = new
                {
                    languageCode = "ru-RU",
                    profanityFilter = false,
                    model = "general",
                    audioFormat = "LINEAR16_PCM",
                    sampleRateHertz = 16000
                }
            },
            audio = new
            {
                content = Convert.ToBase64String(audioBytes)
            }
        };

        var requestContent = new StringContent(JsonSerializer.Serialize(requestJson));
        requestContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");

        var url = $"https://transcribe.api.cloud.yandex.net/speech/stt/v2/longRunningRecognize?folderId={folderId}";
        var response = await HttpClient.PostAsync(url, requestContent, cancellationToken);
        response.EnsureSuccessStatusCode();

        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(responseText);
        var operationId = doc.RootElement.GetProperty("id").GetString()
                          ?? throw new InvalidOperationException("Could not get operation ID from STT response.");

        logger.LogDebug("Started speech recognition with operation ID: {OperationId}", operationId);

        return await WaitForRecognitionResultAsync(operationId, cancellationToken);
    }

    /// <summary>
    /// Ожидает завершения долгой операции распознавания речи и возвращает результат.
    /// </summary>
    /// <param name="operationId">ID операции распознавания.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Расшифрованный текст.</returns>
    private static async Task<string> WaitForRecognitionResultAsync(string operationId, CancellationToken cancellationToken)
    {
        var statusUrl = $"https://operation.api.cloud.yandex.net/operations/{operationId}";
        string? resultText = null;

        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);

            var statusResponse = await HttpClient.GetAsync(statusUrl, cancellationToken);
            statusResponse.EnsureSuccessStatusCode();

            var statusResponseText = await statusResponse.Content.ReadAsStringAsync(cancellationToken);
            using var statusDoc = JsonDocument.Parse(statusResponseText);

            var done = statusDoc.RootElement.GetProperty("done").GetBoolean();

            if (!done)
                continue;

            if (statusDoc.RootElement.TryGetProperty("error", out var errorElement))
            {
                var errorMsg = errorElement.GetString();
                throw new InvalidOperationException($"STT Operation failed: {errorMsg}");
            }

            resultText = statusDoc.RootElement
                .GetProperty("response")
                .GetProperty("chunks")[0]
                .GetProperty("alternatives")[0]
                .GetProperty("text")
                .GetString();
            break; // Выйти из цикла
        }

        return resultText ?? string.Empty;
    }
}