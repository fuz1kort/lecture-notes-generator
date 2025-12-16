using LectureNotesGenerator.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace LectureNotesGenerator.Data;

public class LectureDbContext(DbContextOptions<LectureDbContext> options) : DbContext(options)
{
    public DbSet<Lecture> Lectures { get; set; } = null!;
}