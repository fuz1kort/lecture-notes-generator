using LectureNotesGenerator.Data.Entities;

namespace LectureNotesGenerator.Core.Interfaces.YdbService;

/// <summary>
/// Интерфейс для взаимодействия с YDB (Yandex Database) для хранения и управления метаданными лекций.
/// </summary>
public interface IYdbService
{
    /// <summary>
    /// Сохраняет новую запись о лекции в базу данных.
    /// </summary>
    /// <param name="lecture">Объект лекции, содержащий всю необходимую информацию.</param>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    /// <returns>Асинхронная задача, представляющая операцию сохранения.</returns>
    Task SaveLectureAsync(Lecture lecture, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получает список всех лекций, отсортированных по дате создания (от новых к старым).
    /// </summary>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    /// <returns>Асинхронная задача, возвращающая список всех лекций.</returns>
    Task<List<Lecture>> GetAllLecturesAsync(CancellationToken cancellationToken = default);
}