using backend.Enums;

namespace backend.Models;

public class Group
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    public int TeacherId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public GroupStatus Status { get; set; } = GroupStatus.Draft;

    public int MaxStudents { get; set; }

    public Course? Course { get; set; }

    public Teacher? Teacher { get; set; }

    public ICollection<GroupStudent> GroupStudents { get; set; } = new List<GroupStudent>();
    public ICollection<Session> Sessions { get; set; } = new List<Session>();
    public ICollection<GroupHomeworkAssignment> HomeworkAssignments { get; set; } = new List<GroupHomeworkAssignment>();
}