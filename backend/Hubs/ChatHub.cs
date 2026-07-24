using Microsoft.AspNetCore.SignalR;

namespace backend.Hubs;

public class ChatHub : Hub
{
    // Аргументы ОБЯЗАТЕЛЬНО должны быть string
    public async Task JoinRoom(string homeworkId, string groupId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"hw_{homeworkId}_{groupId}");
    }

    // Аргументы ОБЯЗАТЕЛЬНО должны быть string
    public async Task LeaveRoom(string homeworkId, string groupId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"hw_{homeworkId}_{groupId}");
    }
}
