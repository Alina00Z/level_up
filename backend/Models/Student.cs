namespace backend.Models;

public class Student
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Surname { get; set; } = string.Empty;

    public DateTime BirthDate { get; set; }

    public string? Email { get; set; }

    public string Phone { get; set; } = string.Empty;

    public string? PasswordHash { get; set; }

    public int TotalPoints { get; set; } = 0;

    public int Level { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive { get; set; } = true;


    public ICollection<GroupStudent> GroupStudents { get; set; } = new List<GroupStudent>();
    public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
    public ICollection<StudentPointTransaction> PointTransactions { get; set; } = new List<StudentPointTransaction>();
    public ICollection<StudentAchievement> StudentAchievements { get; set; } = new List<StudentAchievement>();
    public ICollection<HomeworkSubmission> HomeworkSubmissions { get; set; } = new List<HomeworkSubmission>();
    public ICollection<StudentTopicProgress> TopicProgresses { get; set; } = new List<StudentTopicProgress>();
    public ICollection<StudentTopicNote> TopicNotes { get; set; } = new List<StudentTopicNote>();
}
