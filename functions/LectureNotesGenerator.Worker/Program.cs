using LectureNotesGenerator.Data;
using MassTransit;
using EntityFrameworkCore.Ydb.Extensions;
using LectureNotesGenerator.Core.Interfaces.AudioExtractionService;
using LectureNotesGenerator.Core.Interfaces.PdfGenerationService;
using LectureNotesGenerator.Core.Interfaces.SpeechToTextService;
using LectureNotesGenerator.Core.Interfaces.StorageService;
using LectureNotesGenerator.Core.Interfaces.SummaryGenerationService;
using LectureNotesGenerator.Core.Interfaces.VideoDownloadService;
using LectureNotesGenerator.Core.Interfaces.VideoProcessingService;
using LectureNotesGenerator.Infrastructure.Services.AudioExtractionService;
using LectureNotesGenerator.Infrastructure.Services.PdfGenerationService;
using LectureNotesGenerator.Infrastructure.Services.SpeechToTextService;
using LectureNotesGenerator.Infrastructure.Services.StorageService;
using LectureNotesGenerator.Infrastructure.Services.SummaryGenerationService;
using LectureNotesGenerator.Infrastructure.Services.VideoDownloadService;
using LectureNotesGenerator.Infrastructure.Services.VideoProcessingService;
using LectureNotesGenerator.Worker.Consumers;

var builder = WebApplication.CreateBuilder(args);

// DbContext
builder.Services.AddDbContext<LectureDbContext>(options =>
{
    options.UseYdb(builder.Configuration.GetConnectionString("Ydb"));
});

builder.Services.AddScoped<IVideoProcessingService, VideoProcessingService>();
builder.Services.AddScoped<IVideoDownloadService, VideoDownloadService>();
builder.Services.AddScoped<IAudioExtractionService, AudioExtractionService>();
builder.Services.AddScoped<ISpeechToTextService, SpeechToTextService>();
builder.Services.AddScoped<ISummaryGenerationService, SummaryGenerationService>();
builder.Services.AddScoped<IPdfGenerationService, PdfGenerationService>();


builder.Services.AddScoped<IStorageService, YandexStorageService>();

// MassTransit
var accessKey = Environment.GetEnvironmentVariable("YANDEX_ACCESS_KEY")!;
var secretKey = Environment.GetEnvironmentVariable("YANDEX_SECRET_KEY")!;
var queueName = Environment.GetEnvironmentVariable("QUEUE_NAME")!;

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<ProcessLectureConsumer>();

    x.UsingAmazonSqs((context, cfg) =>
    {
        cfg.Host("ru-central1", h =>
        {
            h.Config(new Amazon.SQS.AmazonSQSConfig
            {
                ServiceURL = "https://message-queue.api.cloud.yandex.net",
                AuthenticationRegion = "ru-central1"
            });
            h.AccessKey(accessKey);
            h.SecretKey(secretKey);
        });

        cfg.ReceiveEndpoint(queueName, e =>
        {
            e.ConfigureConsumer<ProcessLectureConsumer>(context);
        });
    });
});

var app = builder.Build();
app.Run();