using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using ChatService.Infrastructure;
using MongoDB.Driver;

namespace ChatService.API.Hubs
{
public class ChatHub : Hub
{
    private readonly IChatMessageService _chatMessageService;
    private readonly IChatRoomService _chatRoomService;
    private readonly ChatDbContext _chatDbContext;

    public ChatHub(IChatMessageService chatMessageService, IChatRoomService chatRoomService, ChatDbContext chatDbContext)
    {
        _chatMessageService = chatMessageService;
        _chatRoomService = chatRoomService;
        _chatDbContext = chatDbContext;
    }

    // Helper method to resolve accountId to userId
    private async Task<string?> GetUserIdFromAccountAsync()
    {
        // Try different claim types for accountId
        var accountIdStr = Context.User?.FindFirst("sub")?.Value ?? 
                          Context.User?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;
        
        Console.WriteLine($"[ChatHub] GetUserIdFromAccountAsync - accountIdStr: {accountIdStr}");
        
        if (string.IsNullOrEmpty(accountIdStr) || !Guid.TryParse(accountIdStr, out var accountId))
        {
            Console.WriteLine($"[ChatHub] Invalid or missing accountId");
            return null;
        }

        var user = await _chatDbContext.ChatUsers.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
        Console.WriteLine($"[ChatHub] Found user: {user?.UserId} for accountId: {accountId}");
        return user?.UserId;
    }

    // Mode switching is now handled by REST API. Remove direct SignalR mode switching methods.
    
    // Switch room mode (AI/Human) via SignalR for realtime updates
    public async Task SwitchRoomMode(string roomId, string mode)
    {
        Console.WriteLine($"[ChatHub] SwitchRoomMode called: roomId={roomId}, mode={mode}");
        try
        {
            // Debug: Log all claims
            Console.WriteLine($"[ChatHub] Context.User is null: {Context.User == null}");
            if (Context.User != null)
            {
                Console.WriteLine($"[ChatHub] Context.User.Identity.IsAuthenticated: {Context.User.Identity?.IsAuthenticated}");
                Console.WriteLine($"[ChatHub] All claims:");
                foreach (var claim in Context.User.Claims)
                {
                    Console.WriteLine($"[ChatHub]   {claim.Type}: {claim.Value}");
                }
            }
            
            // Get actual userId by resolving accountId
            var userId = await GetUserIdFromAccountAsync();
            Console.WriteLine($"[ChatHub] Resolved userId: {userId}");
            
            if (string.IsNullOrEmpty(userId))
            {
                Console.WriteLine($"[ChatHub] Not authenticated - could not resolve userId");
                await Clients.Caller.SendAsync("Error", "Not authenticated");
                return;
            }

            // Check if user has permission to switch mode (admin or room participant)
            var userRole = Context.User?.FindFirst("http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value;
            
            // Check if user is admin
            bool isAdmin = userRole == "Admin";
            
            if (!isAdmin)
            {
                // If not admin, check if user is a participant in the room
                var room = await _chatRoomService.GetByIdAsync(roomId);
                if (room == null)
                {
                    await Clients.Caller.SendAsync("Error", "Room not found");
                    return;
                }
                
                bool isParticipant = room.Participants.Any(p => p.UserId == userId);
                if (!isParticipant)
                {
                    await Clients.Caller.SendAsync("Error", "Permission denied. Only room participants can switch room mode.");
                    return;
                }
            }

            // Validate mode
            if (mode != "AI" && mode != "Human")
            {
                await Clients.Caller.SendAsync("Error", "Invalid mode. Must be 'AI' or 'Human'.");
                return;
            }

            // Call the service to update the room mode
            var modeEnum = mode == "Human" ? SharedPref.Enums.ChatRoomMode.Human : SharedPref.Enums.ChatRoomMode.AI;
            Console.WriteLine($"[ChatHub] Calling UpdateRoomModeAsync: roomId={roomId}, modeEnum={modeEnum}");
            var updatedRoom = await _chatRoomService.UpdateRoomModeAsync(roomId, modeEnum);
            Console.WriteLine($"[ChatHub] UpdateRoomModeAsync result: {(updatedRoom != null ? "Success" : "Failed")}");
            if (updatedRoom == null)
            {
                await Clients.Caller.SendAsync("Error", "Room not found or failed to update mode");
                return;
            }

            // Broadcast mode change to all users in the room
            Console.WriteLine($"[ChatHub] Broadcasting OnModeChanged to group '{roomId}' with payload: roomId={roomId}, mode={mode}, changedBy={userId}");
            await Clients.Group(roomId).SendAsync("OnModeChanged", new { 
                roomId = roomId, 
                mode = mode,
                changedBy = userId,
                timestamp = DateTime.UtcNow
            });
            
            // Also broadcast to all clients as fallback
            Console.WriteLine($"[ChatHub] Broadcasting OnModeChanged to ALL clients as fallback");
            await Clients.All.SendAsync("OnModeChanged", new { 
                roomId = roomId, 
                mode = mode,
                changedBy = userId,
                timestamp = DateTime.UtcNow
            });

            Console.WriteLine($"[ChatHub] Room {roomId} mode switched to {mode} by user {userId}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ChatHub] Error switching room mode: {ex.Message}");
            await Clients.Caller.SendAsync("Error", $"Failed to switch room mode: {ex.Message}");
        }
    }


        public override async Task OnConnectedAsync()
        {
            var userId = await GetUserIdFromAccountAsync();
            Console.WriteLine($"[ChatHub] User connected: {Context.ConnectionId}, UserId: {userId}");
            if (!string.IsNullOrEmpty(userId))
            {
                await Clients.All.SendAsync("UserOnline", userId);
            }
            await base.OnConnectedAsync();
        }


        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = await GetUserIdFromAccountAsync();
            Console.WriteLine($"[ChatHub] User disconnected: {Context.ConnectionId}, UserId: {userId}");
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
                var senderUserId = await GetUserIdFromAccountAsync();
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
            var userId = await GetUserIdFromAccountAsync();
            Console.WriteLine($"[ChatHub] User {Context.ConnectionId} (UserId: {userId}) joining room: {roomId}");
            await Groups.AddToGroupAsync(Context.ConnectionId, roomId);
            await Clients.Group(roomId).SendAsync("UserJoinedRoom", userId ?? Context.ConnectionId, roomId);
        }

        // Rời room
        public async Task LeaveRoom(string roomId)
        {
            var userId = await GetUserIdFromAccountAsync();
            Console.WriteLine($"[ChatHub] User {Context.ConnectionId} (UserId: {userId}) leaving room: {roomId}");
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);
            await Clients.Group(roomId).SendAsync("UserLeftRoom", userId ?? Context.ConnectionId, roomId);
        }

        // Gửi trạng thái typing
        public async Task Typing(string roomId)
        {
            var userId = await GetUserIdFromAccountAsync();
            if (!string.IsNullOrEmpty(userId))
            {
                await Clients.Group(roomId).SendAsync("UserTyping", userId, roomId);
            }
        }

        // Gửi trạng thái đã xem tin nhắn cuối cùng
        public async Task ReadMessage(string roomId, string messageId)
        {
            var userId = await GetUserIdFromAccountAsync();
            if (!string.IsNullOrEmpty(userId))
            {
                await Clients.Group(roomId).SendAsync("UserReadMessage", userId, roomId, messageId);
            }
        }

        // Có thể mở rộng thêm các hàm: gửi typing, gửi thông báo, v.v.
    }
} 