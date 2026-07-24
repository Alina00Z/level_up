namespace backend.Models;

public class CourseTeacher
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    public int TeacherId { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;

    public Course? Course { get; set; }

    public Teacher? Teacher { get; set; }
}