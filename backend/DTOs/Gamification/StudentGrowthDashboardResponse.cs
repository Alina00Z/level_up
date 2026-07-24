namespace backend.DTOs.Gamification;

public class StudentGrowthDashboardResponse
{
    public GrowthCardDto GrowthCard { get; set; } = new();
    public NextBestActionDto NextBestAction { get; set; } = new();
    public List<GrowthEventDto> GrowthEvents { get; set; } = [];
}

public class GrowthCardDto
{
    public int Level { get; set; }
    public int TotalXp { get; set; }
    public int CurrentLevelXp { get; set; }
    public int NextLevelXp { get; set; }
    public int XpToNextLevel { get; set; }
    public int ProgressPercent { get; set; }
    public int CompletedTopics { get; set; }
    public int CompletedHomework { get; set; }
    public int ActiveStreakDays { get; set; }
    public int XpThisWeek { get; set; }
}

public class NextBestActionDto
{
    public string Type { get; set; } = "done";
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? CourseTitle { get; set; }
    public string? GroupName { get; set; }
    public int? CourseId { get; set; }
    public int? TopicId { get; set; }
    public int? HomeworkAssignmentId { get; set; }
    public DateTime? DueDate { get; set; }
    public int RewardXp { get; set; }
    public string ButtonText { get; set; } = string.Empty;
    public string TargetUrl { get; set; } = "/student/courses";
}

public class GrowthEventDto
{
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? XpAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Icon { get; set; } = string.Empty;
}
