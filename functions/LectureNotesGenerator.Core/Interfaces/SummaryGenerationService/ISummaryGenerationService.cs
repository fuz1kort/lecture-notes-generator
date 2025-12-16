namespace LectureNotesGenerator.Core.Interfaces.SummaryGenerationService;

/// <summary>
/// Интерфейс сервиса, отвечающего за генерацию структурированного конспекта из текста с помощью LLM.
/// </summary>
public interface ISummaryGenerationService
{
    /// <summary>
    /// Генерирует структурированный конспект лекции на основе расшифрованного текста.
    /// </summary>
    /// <param name="transcript">Текст лекции, полученный из аудио.</param>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    /// <returns>Структурированный конспект лекции.</returns>
    Task<string> GenerateSummaryAsync(string transcript, CancellationToken cancellationToken);
}