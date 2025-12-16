using LectureNotesGenerator.Core.Interfaces.MessageQueueService;
using LectureNotesGenerator.Core.Interfaces.YdbService;
using LectureNotesGenerator.Data.Entities;
using LectureNotesGenerator.Data.Entities.Enums;
using LectureNotesGenerator.WebApi.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace LectureNotesGenerator.WebApi.Controllers;

[ApiController]
[Route("lecture")]
public class LectureController(IYdbService ydb, IMessageQueueService mq, ILogger<LectureController> logger) : Controller
{
    [HttpPost]
    public async Task<IActionResult> CreateLecture([FromForm] CreateLectureRequest request)
    {
        if (string.IsNullOrEmpty(request.Title) || string.IsNullOrEmpty(request.VideoUrl))
        {
            logger.LogWarning("Validation failed for CreateLecture: Title or VideoUrl missing");
            ModelState.AddModelError("", "Title and VideoUrl are required.");
            var lectures = await ydb.GetAllLecturesAsync();
            return View("LectureList", lectures);
        }

        var lecture = new Lecture
        {
            Id = Guid.NewGuid(),
            Title = request.Title,
            VideoUrl = request.VideoUrl,
            Status = LectureStatus.Queued
        };

        await ydb.SaveLectureAsync(lecture);
        logger.LogInformation("Lecture {LectureId} saved to database", lecture.Id);

        await mq.SendMessageAsync(lecture.Id);
        logger.LogInformation("Lecture {LectureId} sent to queue", lecture.Id);

        // После создания возвращаемся на страницу списка лекций
        var allLectures = await ydb.GetAllLecturesAsync();
        return View("LectureList", allLectures);
    }

    [HttpGet]
    public async Task<IActionResult> GetLectures()
    {
        var lectures = await ydb.GetAllLecturesAsync();
        logger.LogInformation("Retrieved {Count} lectures", lectures.Count);
        return View("LectureList", lectures);
    }
}