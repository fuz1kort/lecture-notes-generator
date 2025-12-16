using LectureNotesGenerator.Core.Interfaces.YdbService;
using LectureNotesGenerator.Data;
using LectureNotesGenerator.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LectureNotesGenerator.Infrastructure.Services.YdbService;

/// <inheritdoc cref="IYdbService"/>
public class YdbService(LectureDbContext lectureDbContext, ILogger<YdbService> logger) : IYdbService
{
    public async Task SaveLectureAsync(Lecture lecture, CancellationToken cancellationToken = default)
    {
        try
        {
            await lectureDbContext.Lectures.AddAsync(lecture, cancellationToken);
            await lectureDbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Lecture {LectureId} added successfully", lecture.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding lecture {LectureId}", lecture.Id);
            throw;
        }
    }

    public async Task<List<Lecture>> GetAllLecturesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await lectureDbContext.Lectures
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving all lectures");
            throw;
        }
    }
}