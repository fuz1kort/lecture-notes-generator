namespace LectureNotesGenerator.Core.Interfaces.VideoDownloadService;

/// <summary>
/// Интерфейс сервиса, отвечающего за валидацию и скачивание видеофайлов.
/// </summary>
public interface IVideoDownloadService
{
    /// <summary>
    /// Проверяет, является ли публичная ссылка на Яндекс Диск действительной и доступной для скачивания.
    /// </summary>
    /// <param name="url">Публичная ссылка на файл на Яндекс Диске.</param>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    /// <returns><c>true</c>, если ссылка действительна, иначе <c>false</c>.</returns>
    Task<bool> ValidateVideoUrlAsync(string url, CancellationToken cancellationToken);

    /// <summary>
    /// Скачивает видео по публичной ссылке во временный файл на локальной машине.
    /// </summary>
    /// <param name="url">Публичная ссылка на видеофайл на Яндекс Диске.</param>
    /// <param name="lectureId">Уникальный идентификатор лекции, используется для логирования.</param>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    /// <returns>Путь к локальному временному файлу с видео.</returns>
    Task<string> DownloadVideoAsync(string url, Guid lectureId, CancellationToken cancellationToken);
}