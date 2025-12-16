using System.ComponentModel.DataAnnotations;
using LectureNotesGenerator.Data.Entities.Enums;

namespace LectureNotesGenerator.Data.Entities;

/// <summary>
/// Модель лекции, представляющая задание на генерацию конспекта из видеолекции.
/// </summary>
public class Lecture
{
    /// <summary>
    /// Уникальный идентификатор задания на генерацию конспекта.
    /// </summary>
    [Key]
    public required Guid Id { get; init; }

    /// <summary>
    /// Название лекции, заданное пользователем.
    /// </summary>
    [MaxLength(200)]
    public required string Title { get; init; }

    /// <summary>
    /// Публичная ссылка на видеофайл, предоставленная пользователем для обработки.
    /// </summary>
    [MaxLength(2048)]
    public required string VideoUrl { get; init; }

    /// <summary>
    /// Текущий статус задания (например, "В очереди", "В обработке", "Успешно завершено", "Ошибка").
    /// </summary>
    public LectureStatus Status { get; set; }

    /// <summary>
    /// Дата и время создания задания.
    /// </summary>
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Ссылка для скачивания готового PDF-документа с конспектом.
    /// Активна и отображается только при успешном завершении обработки.
    /// </summary>
    [MaxLength(2048)]
    public string? PdfUrl { get; set; }

    /// <summary>
    /// Сообщение об ошибке, возникшей в процессе обработки.
    /// Отображается только при статусе "Ошибка".
    /// </summary>
    [MaxLength(512)]
    public string? ErrorMessage { get; set; }
}