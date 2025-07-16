using ChatService.Domain.Entities;

namespace ChatService.Infrastructure.Repositories
{
    public interface IChatMessageRepository
    {
        Task<ChatMessage> CreateAsync(ChatMessage message);
        Task<ChatMessage?> GetByIdAsync(string id);
        Task<List<ChatMessage>> GetByRoomIdAsync(string roomId, int skip, int take);
        Task<ChatMessage> UpdateAsync(ChatMessage message);
        Task<bool> DeleteAsync(string id);
        Task<bool> MarkAsReadAsync(string messageId, string userId);
        Task<bool> MarkRoomMessagesAsReadAsync(string roomId, string userId);
        Task<List<ChatMessage>> GetUnreadMessagesAsync(string roomId, string userId);
        Task<int> GetUnreadCountAsync(string roomId, string userId);
        Task<bool> AddReactionAsync(string messageId, string userId, string reaction);
        Task<bool> RemoveReactionAsync(string messageId, string userId, string reaction);
        Task<List<string>> GetMessageReactionsAsync(string messageId);
        Task<ChatMessage?> GetLastMessageAsync(string roomId);
    }
} 