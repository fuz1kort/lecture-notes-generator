using LectureNotesGenerator.Data.Entities.Enums;

namespace LectureNotesGenerator.Core.Interfaces.VideoProcessingService;

/// <summary>
/// Интерфейс сервиса, отвечающего за полный процесс обработки лекции: от получения видео до генерации PDF.
/// </summary>
public interface IVideoProcessingService
{
    /// <summary>
    /// Асинхронно обрабатывает лекцию: скачивает видео, извлекает аудио, транскрибирует, генерирует конспект и создает PDF.
    /// </summary>
    /// <param name="lectureId">Уникальный идентификатор лекции в базе данных.</param>
    /// <param name="videoUrl">Публичная ссылка на видеофайл на Яндекс Диске.</param>
    /// <param name="title">Заголовок лекции, который будет использован в PDF.</param>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    /// <returns>Финальный статус лекции (<see cref="LectureStatus"/>).</returns>
    Task<LectureStatus> ProcessLectureAsync(Guid lectureId, string videoUrl, string title, CancellationToken cancellationToken);
}