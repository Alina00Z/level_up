namespace backend.Models;

public class StudentTopicNote
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public int CourseTopicId { get; set; }

    public string Content { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    public string UnderstoodText { get; set; } = string.Empty;

    public string DifficultText { get; set; } = string.Empty;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Student? Student { get; set; }

    public CourseTopic? CourseTopic { get; set; }
}
