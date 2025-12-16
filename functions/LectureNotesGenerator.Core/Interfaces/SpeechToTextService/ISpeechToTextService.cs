namespace LectureNotesGenerator.Core.Interfaces.SpeechToTextService;

/// <summary>
/// Интерфейс сервиса, отвечающего за преобразование аудиофайла в текст с помощью Yandex SpeechKit.
/// </summary>
public interface ISpeechToTextService
{
    /// <summary>
    /// Преобразует аудиофайл в текст с использованием Yandex SpeechKit.
    /// </summary>
    /// <param name="audioPath">Путь к аудиофайлу формата WAV (16kHz, mono).</param>
    /// <param name="cancellationToken">Токен отмены для асинхронной операции.</param>
    /// <returns>Расшифрованный текст лекции.</returns>
    Task<string> ConvertAudioToTextAsync(string audioPath, CancellationToken cancellationToken);
}