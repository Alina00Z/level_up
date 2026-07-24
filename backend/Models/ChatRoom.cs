namespace backend.Models;

public class ChatRoom
{
    public int Id { get; set; }

    // Вместо GroupHomeworkAssignmentId делаем два понятных поля:
    public int HomeworkAssignmentId { get; set; }
    public int GroupId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public HomeworkAssignment? HomeworkAssignment { get; set; }
    public Group? Group { get; set; }

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
