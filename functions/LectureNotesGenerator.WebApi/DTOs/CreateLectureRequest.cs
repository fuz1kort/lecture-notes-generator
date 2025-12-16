namespace LectureNotesGenerator.WebApi.DTOs;

/// <summary>
/// DTO для запроса на создание новой лекции.
/// </summary>
public class CreateLectureRequest
{
    /// <summary>
    /// Название лекции, которое будет присвоено новому заданию.
    /// </summary>
    public string Title { get; init; } = null!;

    /// <summary>
    /// Публичная ссылка на видеофайл с лекцией, предоставленная пользователем для последующей обработки.
    /// </summary>
    public string VideoUrl { get; init; } = null!;
}