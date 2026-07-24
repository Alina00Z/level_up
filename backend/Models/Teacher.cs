namespace backend.Models;

public class Teacher
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Surname { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string Phone { get; set; } = string.Empty;

    public string? PasswordHash { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Group> Groups { get; set; } = new List<Group>();

    public ICollection<Session> Sessions { get; set; } = new List<Session>();

    public ICollection<CourseTeacher> CourseTeachers { get; set; } = new List<CourseTeacher>();
}