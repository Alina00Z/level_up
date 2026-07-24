namespace backend.Models;

public class GroupHomeworkAssignment
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public int HomeworkAssignmentId { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Group? Group { get; set; }
    public HomeworkAssignment? HomeworkAssignment { get; set; }
}
