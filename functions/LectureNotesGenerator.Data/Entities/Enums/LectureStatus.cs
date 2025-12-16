namespace LectureNotesGenerator.Data.Entities.Enums;

/// <summary>
/// Статусы лекции
/// </summary>
public enum LectureStatus
{
    /// <summary>
    /// В очереди
    /// </summary>
    Queued,

    /// <summary>
    /// В обработке
    /// </summary>
    InProgress,

    /// <summary>
    /// Успешно завершено
    /// </summary>
    Done,

    /// <summary>
    /// Ошибка
    /// </summary>
    Error
}