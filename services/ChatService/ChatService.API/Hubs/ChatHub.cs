using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ChatService.API.Hubs
{
public class ChatHub : Hub
{
    private readonly IChatMessageService _chatMessageService;
    private readonly IChatRoomService _chatRoomService;

    public ChatHub(IChatMessageService chatMessageService, IChatRoomService chatRoomService)
    {
        _chatMessageService = chatMessageService;
        _chatRoomService = chatRoomService;
    }

    // Mode switching is now handled by REST API. Remove direct SignalR mode switching methods.


        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.FindFirst("sub")?.Value;
            Console.WriteLine($"[ChatHub] User connected: {Context.ConnectionId}, User: {userId}");
            if (!string.IsNullOrEmpty(userId))
            {
                await Clients.All.SendAsync("UserOnline", userId);
            }
            await base.OnConnectedAsync();
        }


        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.User?.FindFirst("sub")?.Value;
            Console.WriteLine($"[ChatHub] User disconnected: {Context.ConnectionId}, User: {userId}");
            if (!string.IsNullOrEmpty(userId))
            {
                await Clients.All.SendAsync("UserOffline", userId);
            }
            await base.OnDisconnectedAsync(exception);
        }

        // Gửi tin nhắn tới một room (now saves and broadcasts full message object)
        public async Task SendMessageToRoom(string roomId, string content)
        {
            try
            {
                var senderUserId = Context.User?.FindFirst("sub")?.Value;
                if (string.IsNullOrEmpty(senderUserId))
                {
                    await Clients.Caller.SendAsync("Error", "Not authenticated");
                    return;
                }
                var room = await _chatRoomService.GetByIdAsync(roomId);
                if (room == null)
                {
                    await Clients.Caller.SendAsync("Error", "Room not found");
                    return;
                }
                // Kiểm tra user có trong phòng không
                if (!room.Participants.Any(p => p.UserId == senderUserId))
                {
                    await Clients.Caller.SendAsync("Error", "You are not a participant of this room");
                    return;
                }
                var createDto = new CreateMessageDto
                {
                    RoomId = roomId,
                    SenderUserId = senderUserId,
                    Content = content,
                    Type = 0 // Text
                };
                var messageDto = await _chatMessageService.SendMessageAsync(createDto);
                await Clients.Group(roomId).SendAsync("ReceiveMessage", messageDto);
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", $"SendMessageToRoom failed: {ex.Message}");
            }
        }

        // Tham gia room
        public async Task JoinRoom(string roomId)
        {
            var userId = Context.User?.FindFirst("sub")?.Value;
            Console.WriteLine($"[ChatHub] User {Context.ConnectionId} (User: {userId}) joining room: {roomId}");
            await Groups.AddToGroupAsync(Context.ConnectionId, roomId);
            await Clients.Group(roomId).SendAsync("UserJoinedRoom", userId ?? Context.ConnectionId, roomId);
        }

        // Rời room
        public async Task LeaveRoom(string roomId)
        {
            var userId = Context.User?.FindFirst("sub")?.Value;
            Console.WriteLine($"[ChatHub] User {Context.ConnectionId} (User: {userId}) leaving room: {roomId}");
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);
            await Clients.Group(roomId).SendAsync("UserLeftRoom", userId ?? Context.ConnectionId, roomId);
        }

        // Gửi trạng thái typing
        public async Task Typing(string roomId)
        {
            var userId = Context.User?.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                await Clients.Group(roomId).SendAsync("UserTyping", userId, roomId);
            }
        }

        // Gửi trạng thái đã xem tin nhắn cuối cùng
        public async Task ReadMessage(string roomId, string messageId)
        {
            var userId = Context.User?.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                await Clients.Group(roomId).SendAsync("UserReadMessage", userId, roomId, messageId);
            }
        }

        // Có thể mở rộng thêm các hàm: gửi typing, gửi thông báo, v.v.
    }
} 