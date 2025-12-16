using Amazon.S3;
using Amazon.S3.Model;
using LectureNotesGenerator.Core.Interfaces.StorageService;

namespace LectureNotesGenerator.Infrastructure.Services.StorageService;

public class YandexStorageService : IStorageService
{
    private readonly string _bucketName = Environment.GetEnvironmentVariable("YANDEX_BUCKET_NAME")!;
    private readonly string _accessKey = Environment.GetEnvironmentVariable("YANDEX_STORAGE_ACCESS_KEY")!;
    private readonly string _secretKey = Environment.GetEnvironmentVariable("YANDEX_STORAGE_SECRET_KEY")!;
    private readonly AmazonS3Config _s3Config = new()
    {
        ServiceURL = "https://s3.yandexcloud.net"
    };

    public string GenerateObjectKey(Guid lectureId, string type)
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        return type.ToLower() switch
        {
            "video" => $"lectures/{lectureId}/video_{timestamp}.mp4",
            "audio" => $"lectures/{lectureId}/audio_{timestamp}.wav",
            "transcript" => $"lectures/{lectureId}/transcript_{timestamp}.txt",
            "pdf" => $"lectures/{lectureId}/notes_{timestamp}.pdf",
            _ => throw new ArgumentException("Unknown type", nameof(type))
        };
    }

    public async Task<string> GetFileUrlAsync(string objectKey)
    {
        using var s3Client = new AmazonS3Client(_accessKey, _secretKey, _s3Config);

        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucketName,
            Key = objectKey,
            Expires = DateTime.UtcNow.AddHours(1)
        };

        var signedUrl = await s3Client.GetPreSignedURLAsync(request);
        return signedUrl;
    }

    public async Task<string> UploadFileAsync(string localPath, string objectKey, CancellationToken cancellationToken = default)
    {
        using var s3Client = new AmazonS3Client(_accessKey, _secretKey, _s3Config);

        await s3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucketName,
            Key = objectKey,
            FilePath = localPath,
            CannedACL = S3CannedACL.Private
        }, cancellationToken);

        return objectKey; // или URL, если нужно
    }
}