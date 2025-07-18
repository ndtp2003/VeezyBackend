using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace ChatService.API.Hubs
{
    public class ChatHub : Hub
    {
        // Gửi tin nhắn tới một room
        public async Task SendMessageToRoom(string roomId, string message)
        {
            await Clients.Group(roomId).SendAsync("ReceiveMessage", message);
        }

        // Tham gia room
        public async Task JoinRoom(string roomId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, roomId);
        }

        // Rời room
        public async Task LeaveRoom(string roomId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);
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