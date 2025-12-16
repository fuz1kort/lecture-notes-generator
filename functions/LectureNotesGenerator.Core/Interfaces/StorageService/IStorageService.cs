namespace LectureNotesGenerator.Core.Interfaces.StorageService;

/// <summary>
///
/// </summary>
public interface IStorageService
{
    /// <summary>
    /// Загружает локальный файл в Object Storage и возвращает URL или ключ объекта
    /// </summary>
    Task<string> UploadFileAsync(string localPath, string objectKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Генерирует ключ объекта для хранения в Object Storage
    /// </summary>
    string GenerateObjectKey(Guid lectureId, string type);

    /// <summary>
    /// Возвращает публичную ссылку на объект в Object Storage по ключу
    /// </summary>
    Task<string> GetFileUrlAsync(string objectKey);
}