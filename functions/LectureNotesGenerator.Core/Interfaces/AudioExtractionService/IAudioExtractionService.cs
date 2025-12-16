namespace LectureNotesGenerator.Core.Interfaces.AudioExtractionService;

/// <summary>
/// Интерфейс сервиса, отвечающего за извлечение аудиодорожки из видеофайла.
/// </summary>
public interface IAudioExtractionService
{
    /// <summary>
    /// Извлекает аудио из видеофайла и возвращает путь к новому аудиофайлу в формате WAV.
    /// </summary>
    /// <param name="videoPath">Путь к видеофайлу.</param>
    /// <returns>Путь к извлечённому аудиофайлу.</returns>
    Task<string> ExtractAudioAsync(string videoPath);
}