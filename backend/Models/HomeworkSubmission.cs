using backend.Enums;

namespace backend.Models;

public class HomeworkSubmission
{
    public int Id { get; set; }
    public int HomeworkAssignmentId { get; set; }
    public int StudentId { get; set; }
    public string? AnswerText { get; set; }
    public string? AnswerCode { get; set; }
    public int AttemptNumber { get; set; } = 1;
    public HomeworkSubmissionStatus Status { get; set; } = HomeworkSubmissionStatus.NotSubmitted;
    public int? PointsAwarded { get; set; }
    public string? TeacherComment { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? CheckedAt { get; set; }

    public HomeworkAssignment? HomeworkAssignment { get; set; }
    public Student? Student { get; set; }
    public ICollection<HomeworkSubmissionVersion> Versions { get; set; } = new List<HomeworkSubmissionVersion>();
}
