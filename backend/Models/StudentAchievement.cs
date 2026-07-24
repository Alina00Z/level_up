namespace backend.Models;

public class StudentAchievement
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int AchievementId { get; set; }
    public int? CourseId { get; set; }
    public DateTime EarnedAt { get; set; } = DateTime.UtcNow;
    public string? Comment { get; set; }

    public Student? Student { get; set; }
    public Achievement? Achievement { get; set; }
    public Course? Course { get; set; }
}
