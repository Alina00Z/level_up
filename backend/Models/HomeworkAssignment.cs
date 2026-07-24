namespace backend.Models;

public class HomeworkAssignment
{
    public int Id { get; set; }
    public int CourseTopicId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? TeacherText { get; set; }
    public string? StudentText { get; set; }
    public int MaxPoints { get; set; } = 0;
    public DateTime? DueDate { get; set; }
    public bool IsRequired { get; set; } = true;
    public bool RequiresSubmission { get; set; } = false;
    public string? CodeLanguage { get; set; }
    public string? StarterCode { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int? SessionId { get; set; }

    public CourseTopic? CourseTopic { get; set; }
    public Session? Session { get; set; }
    public ICollection<HomeworkSubmission> Submissions { get; set; } = new List<HomeworkSubmission>();
    public ICollection<GroupHomeworkAssignment> GroupAssignments { get; set; } = new List<GroupHomeworkAssignment>();
}
