using backend.Enums;

namespace backend.Models;

public class Attendance
{
    public int Id { get; set; }
    public int SessionId { get; set; }

    public int StudentId { get; set; }
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
    public string? Comment { get; set; }
    public DateTime MarkedAt { get; set; } = DateTime.UtcNow;

    public Session? Session { get; set; }
    public Student? Student { get; set; }
}
