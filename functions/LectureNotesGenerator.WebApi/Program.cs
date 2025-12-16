using Amazon.SQS;
using EntityFrameworkCore.Ydb.Extensions;
using LectureNotesGenerator.Core.Interfaces.MessageQueueService;
using LectureNotesGenerator.Core.Interfaces.YdbService;
using LectureNotesGenerator.Data;
using LectureNotesGenerator.Infrastructure.Services.MessageQueueService;
using LectureNotesGenerator.Infrastructure.Services.YdbService;
using MassTransit;

var builder = WebApplication.CreateBuilder(args);

// Добавляем сервисы
builder.Services.AddScoped<IYdbService, YdbService>();
builder.Services.AddSingleton<IMessageQueueService, MessageQueueService>();

builder.Services.AddDbContext<LectureDbContext>(options =>
{
    options.UseYdb(builder.Configuration.GetConnectionString("Ydb"));
});

var accessKey = Environment.GetEnvironmentVariable("YANDEX_MQ_ACCESS_KEY") ??
                throw new InvalidOperationException("YANDEX_MQ_ACCESS_KEY is not set");
var secretKey = Environment.GetEnvironmentVariable("YANDEX_MQ_SECRET_KEY") ??
                throw new InvalidOperationException("YANDEX_MQ_SECRET_KEY is not set");

builder.Services.AddMassTransit(x =>
{
    x.UsingAmazonSqs((context, cfg) =>
    {
        var sqsConfig = new AmazonSQSConfig
        {
            ServiceURL = "https://message-queue.api.cloud.yandex.net",
            AuthenticationRegion = "ru-central1"
        };
        cfg.Host("ru-central1", h =>
        {
            h.Config(sqsConfig);
            h.AccessKey(accessKey);
            h.SecretKey(secretKey);
        });
    });
});

builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

app.Run();