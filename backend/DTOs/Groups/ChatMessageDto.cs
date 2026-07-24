namespace backend.DTOs.Groups;

public class ChatMessageDto
{
    public int ChatRoomId { get; set; }

    public int GroupHomeworkAssignmentId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;


}