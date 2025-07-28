using ChatService.Domain.Entities;

namespace ChatService.Infrastructure.Repositories
{
    public interface IChatRoomRepository
    {
        Task<ChatRoom> CreateAsync(ChatRoom chatRoom);
        Task<ChatRoom?> GetByIdAsync(string id);
        Task<List<ChatRoom>> GetByUserIdAsync(string userId);
        Task<ChatRoom?> GetPrivateChatRoomAsync(string userId1, string userId2);
        Task<ChatRoom> UpdateAsync(ChatRoom chatRoom);
        Task<bool> DeleteAsync(string id);
        Task<bool> AddParticipantAsync(string roomId, string userId);
        Task<bool> RemoveParticipantAsync(string roomId, string userId);
        Task<bool> IsUserInRoomAsync(string roomId, string userId);
        Task<List<ChatParticipant>> GetRoomParticipantsAsync(string roomId);
        Task<bool> UpdateLastMessageAsync(string roomId, string messageId, DateTime timestamp);
        Task<ChatRoom?> GetByEventIdAsync(string eventId);
        Task<List<ChatRoom>> GetAllByEventIdAsync(string eventId);
        Task<List<ChatRoom>> GetAllPrivateRoomsAsync();
        Task<List<ChatRoom>> GetAllAsync();
        Task<int> GetTotalCountAsync();
        Task<int> GetActiveCountAsync();
    }
} 