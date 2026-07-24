namespace backend.DTOs.Groups; 
public class SendMessageDto
{
    public int ChatRoomId { get; set; }
    public int SenderId { get; set; }
    public string SenderType { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}