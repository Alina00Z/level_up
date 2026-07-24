using System.Security.Claims;
using backend.Data;
using backend.Hubs;
using backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IHubContext<ChatHub> _hubContext;

    public ChatController(AppDbContext context, IHubContext<ChatHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    [HttpGet("assignment/{homeworkId}/group/{groupId}")]
    public async Task<IActionResult> GetChat(int homeworkId, int groupId)
    {
        // 1. Ищем или создаем чат
        var chat = await _context.ChatRooms
            .Include(x => x.Messages)
            .FirstOrDefaultAsync(x => x.HomeworkAssignmentId == homeworkId && x.GroupId == groupId);

        if (chat == null)
        {
            chat = new ChatRoom
            {
                HomeworkAssignmentId = homeworkId,
                GroupId = groupId
            };

            _context.ChatRooms.Add(chat);
            await _context.SaveChangesAsync();
        }

        // 2. Находим название домашнего задания
        var assignmentTitle = await _context.HomeworkAssignments
            .Where(a => a.Id == homeworkId)
            .Select(a => a.Title)
            .FirstOrDefaultAsync() ?? "Обсуждение задания";

        // 3. Вытягиваем и форматируем сообщения из базы данных (ваш рабочий код с именами)
        var messagesFromDb = await _context.ChatMessages
            .Where(m => m.ChatRoomId == chat.Id)
            .OrderBy(m => m.SentAt)
            .ToListAsync();

        var formattedMessages = new List<object>();
        foreach (var m in messagesFromDb)
        {
            string fullName = "Пользователь";

            if (m.SenderType == "Student")
            {
                var student = await _context.Students.FirstOrDefaultAsync(s => s.Id == m.SenderId);
                if (student != null) fullName = $"{student.Name} {student.Surname}".Trim();
            }
            else if (m.SenderType == "Teacher")
            {
                var teacher = await _context.Teachers.FirstOrDefaultAsync(t => t.Id == m.SenderId);
                if (teacher != null) fullName = $"{teacher.Name} {teacher.Surname}".Trim();
            }

            formattedMessages.Add(new
            {
                m.Id,
                m.Text,
                m.SenderId,
                m.SenderType,
                m.SentAt,
                SenderFullName = fullName
            });
        }

        // 4. Добавляем HomeworkTitle в возвращаемый объект
        return Ok(new
        {
            chat.Id,
            chat.HomeworkAssignmentId,
            chat.GroupId,
            HomeworkTitle = assignmentTitle, // 📣 Отправляем название ДЗ!
            Messages = formattedMessages
        });
    }



    [HttpPost("message")]
    public async Task<IActionResult> SendMessage([FromBody] SendMessageDto dto)
    {
        var chat = await _context.ChatRooms
            .FirstOrDefaultAsync(x => x.Id == dto.ChatRoomId);

        if (chat == null)
            return NotFound("Chat not found");

        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var role = User.FindFirst(ClaimTypes.Role)!.Value;
        
        // 👤 Вытягиваем имя и фамилию из токена текущего пользователя
        var firstName = User.FindFirst("name")?.Value ?? "Пользователь";
        var lastName = User.FindFirst("surname")?.Value ?? "";
        var fullName = $"{firstName} {lastName}".Trim();

        var message = new ChatMessage
        {
            ChatRoomId = dto.ChatRoomId,
            SenderId = userId,
            SenderType = role, // Храним роль (Teacher/Student) для логики стилей цвета
            Text = dto.Text,
            SentAt = DateTime.UtcNow
            // Если у вас в таблице ChatMessages есть поле для хранения FullName, 
            // запишите его туда, например: message.SenderFullName = fullName;
        };

        _context.ChatMessages.Add(message);
        await _context.SaveChangesAsync();

        string groupName = $"hw_{chat.HomeworkAssignmentId}_{chat.GroupId}";
        
        await _hubContext.Clients.Group(groupName).SendAsync("ReceiveMessage", new
        {
            message.Id,
            message.Text,
            message.SenderId,
            message.SenderType, 
            message.SentAt,
            SenderFullName = fullName // 📣 Отправляем полное имя в SignalR!
        });

        return Ok(new
        {
            message.Id,
            message.ChatRoomId,
            message.SenderId,
            message.SenderType,
            message.Text,
            message.SentAt
        });
    }

}

// Убедитесь, что DTO объявлен правильно и не использует старые поля
public class SendMessageDto
{
    public int ChatRoomId { get; set; }
    public string Text { get; set; } = string.Empty;
}
