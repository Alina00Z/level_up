using backend.Enums;

namespace backend.Models;

public class Achievement
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public bool IsManual { get; set; } = false;
    public AchievementConditionType? ConditionType { get; set; } = AchievementConditionType.TotalPoints;
    public int? RequiredValue { get; set; } = 1;
    public int? CourseId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public Course? Course { get; set; }
    public ICollection<StudentAchievement> StudentAchievements { get; set; } = new List<StudentAchievement>();
}
