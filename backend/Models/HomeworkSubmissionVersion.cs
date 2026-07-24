namespace backend.Models;

public class HomeworkSubmissionVersion
{
    public int Id { get; set; }
    public int HomeworkSubmissionId { get; set; }
    public int VersionNumber { get; set; }
    public string? AnswerText { get; set; }
    public string? AnswerCode { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public HomeworkSubmission? HomeworkSubmission { get; set; }
}
