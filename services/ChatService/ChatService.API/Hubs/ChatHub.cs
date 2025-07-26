using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace ChatService.API.Hubs
{
    public class ChatHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            Console.WriteLine($"[ChatHub] User connected: {Context.ConnectionId}");
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            Console.WriteLine($"[ChatHub] User disconnected: {Context.ConnectionId}");
            await base.OnDisconnectedAsync(exception);
        }

        // Gửi tin nhắn tới một room
        public async Task SendMessageToRoom(string roomId, string message)
        {
            Console.WriteLine($"[ChatHub] Sending message to room {roomId}: {message}");
            await Clients.Group(roomId).SendAsync("ReceiveMessage", message);
        }

        // Tham gia room
        public async Task JoinRoom(string roomId)
        {
            Console.WriteLine($"[ChatHub] User {Context.ConnectionId} joining room: {roomId}");
            await Groups.AddToGroupAsync(Context.ConnectionId, roomId);
            await Clients.Group(roomId).SendAsync("UserJoinedRoom", Context.ConnectionId, roomId);
        }

        // Rời room
        public async Task LeaveRoom(string roomId)
        {
            Console.WriteLine($"[ChatHub] User {Context.ConnectionId} leaving room: {roomId}");
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);
            await Clients.Group(roomId).SendAsync("UserLeftRoom", Context.ConnectionId, roomId);
        }

        // Thông báo trạng thái online
        public async Task SetUserOnline(string userId)
        {
            await Clients.All.SendAsync("UserOnline", userId);
        }

        // Thông báo trạng thái offline
        public async Task SetUserOffline(string userId)
        {
            await Clients.All.SendAsync("UserOffline", userId);
        }

        // Có thể mở rộng thêm các hàm: gửi typing, gửi thông báo, v.v.
    }
} 