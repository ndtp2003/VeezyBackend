using ChatService.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;
using ChatService.API.Hubs;

namespace ChatService.API.Services
{
    public class ChatNotificationService : IChatNotificationService
    {
        private readonly IHubContext<ChatHub> _hubContext;

        public ChatNotificationService(IHubContext<ChatHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task NotifyRoomCreated(string roomId, object roomData)
        {
            Console.WriteLine($"[ChatNotificationService] Broadcasting OnChatRoomCreated for room {roomId}");
            await _hubContext.Clients.All.SendAsync("OnChatRoomCreated", roomData);
            Console.WriteLine($"[ChatNotificationService] OnChatRoomCreated broadcast completed for room {roomId}");
        }

        public async Task NotifyUserJoinedRoom(string userId, object joinData)
        {
            await _hubContext.Clients.User(userId).SendAsync("OnJoinedRoom", joinData);
        }

        public async Task NotifyParticipantAdded(string roomId, object participantData)
        {
            await _hubContext.Clients.Group(roomId).SendAsync("OnParticipantAdded", participantData);
        }

        public async Task NotifyParticipantRemoved(string roomId, object participantData)
        {
            await _hubContext.Clients.Group(roomId).SendAsync("OnParticipantRemoved", participantData);
        }
    }
}
