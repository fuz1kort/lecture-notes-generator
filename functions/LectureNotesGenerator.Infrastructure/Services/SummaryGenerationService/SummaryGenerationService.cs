using System.Net.Http.Json;
using System.Text.Json;
using LectureNotesGenerator.Core.Interfaces.SummaryGenerationService;
using Microsoft.Extensions.Logging;

namespace LectureNotesGenerator.Infrastructure.Services.SummaryGenerationService;

/// <summary>
/// Реализация сервиса для генерации конспекта с использованием YandexGPT.
/// </summary>
public class SummaryGenerationService(ILogger<SummaryGenerationService> logger) : ISummaryGenerationService
{
    private static readonly HttpClient HttpClient = new();

    /// <inheritdoc />
    public async Task<string> GenerateSummaryAsync(string transcript, CancellationToken cancellationToken)
    {
        var apiKey = Environment.GetEnvironmentVariable("YANDEXGPT_API_KEY")
                     ?? throw new InvalidOperationException("YANDEXGPT_API_KEY is not set");

        var folderId = Environment.GetEnvironmentVariable("YANDEX_FOLDER_ID")
                       ?? throw new InvalidOperationException("YANDEX_FOLDER_ID is not set");

        const string url = "https://llm.api.cloud.yandex.net/foundationModels/v1/completion";

        var prompt = $"Задача: Сделай краткий структурированный конспект по следующему тексту: {transcript}";

        var payload = new
        {
            modelUri = $"gpt://{folderId}/yandexgpt/latest",
            completionOptions = new
            {
                stream = false,
                temperature = 0.2,
                maxTokens = 1000
            },
            messages = new[]
            {
                new { role = "user", text = prompt }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Content = JsonContent.Create(payload);
        request.Headers.Add("Authorization", $"Api-Key {apiKey}");

        try
        {
            using var response = await HttpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(contentStream, cancellationToken: cancellationToken);

            var summary = doc.RootElement
                .GetProperty("result")
                .GetProperty("alternatives")[0]
                .GetProperty("message")
                .GetProperty("text")
                .GetString()
                ?.Trim() ?? "";

            logger.LogDebug("Summary generated successfully.");
            return summary;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to generate summary via YandexGPT");
            return "Не удалось сгенерировать конспект";
        }
    }
}