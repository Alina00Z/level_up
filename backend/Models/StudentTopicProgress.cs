using backend.Enums;

namespace backend.Models;

public class StudentTopicProgress
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public int CourseTopicId { get; set; }

    public bool AttendanceCompleted { get; set; } = false;

    public bool HomeworkCompleted { get; set; } = false;

    public bool IsCompleted { get; set; } = false;

    public bool IsManuallyCompleted { get; set; } = false;

    public StudentTopicMasteryLevel MasteryLevel { get; set; } = StudentTopicMasteryLevel.NotStarted;

    public string? ManualComment { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Student? Student { get; set; }

    public CourseTopic? CourseTopic { get; set; }
}
