using backend.Enums;

namespace backend.Models;

public class StudentPointTransaction
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public int Amount { get; set; }

    public StudentPointReason Reason { get; set; } = StudentPointReason.Manual;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int? SessionId { get; set; }
    public int? GroupId { get; set; }


    public int? HomeworkAssignmentId { get; set; }

    public int? TeacherId { get; set; }

    public Student? Student { get; set; }

    public Session? Session { get; set; }
    public Group? Group { get; set; }
    public HomeworkAssignment? HomeworkAssignment { get; set; }
    public Teacher? Teacher { get; set; }
}
