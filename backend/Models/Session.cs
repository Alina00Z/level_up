using backend.Enums;

namespace backend.Models;

public class Session
{
    public int Id { get; set; }
    public int GroupId { get; set; }

    public int CourseTopicId { get; set; }
    public int TeacherId { get; set; }

    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }

    public SessionStatus Status { get; set; } = SessionStatus.Planned;

    public Group? Group { get; set; }
    public CourseTopic? CourseTopic { get; set; }
    public Teacher? Teacher { get; set; }

    public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
}
