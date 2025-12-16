namespace LectureNotesGenerator.Core.Interfaces.PdfGenerationService;

/// <summary>
/// Интерфейс сервиса, отвечающего за генерацию PDF-файла с конспектом и его загрузку в Object Storage.
/// </summary>
public interface IPdfGenerationService
{
    /// <summary>
    /// Генерирует PDF-файл с конспектом и загружает его в Object Storage.
    /// </summary>
    /// <param name="summary">Сгенерированный конспект.</param>
    /// <param name="title">Заголовок лекции.</param>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    /// <returns>Публичный URL на загруженный PDF.</returns>
    Task<string> GeneratePdfAsync(string summary, string title, CancellationToken cancellationToken);
}