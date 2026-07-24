using backend.Enums;

namespace backend.Models;

public class GroupStudent
{
    public int Id { get; set; }

    public int GroupId { get; set; }

    public int StudentId { get; set; }

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    public GroupStudentStatus Status { get; set; } = GroupStudentStatus.Active;

    public Group? Group { get; set; }

    public Student? Student { get; set; }
}