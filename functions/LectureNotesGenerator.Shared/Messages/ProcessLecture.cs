namespace LectureNotesGenerator.Shared.Messages;

/// <summary>
/// DTO для передачи данных о задании на генерацию конспекта в асинхронный обработчик.
/// </summary>
public record ProcessLecture
{
    /// <summary>
    /// Уникальный идентификатор лекции, которую необходимо обработать.
    /// </summary>
    public Guid LectureId { get; init; }
}