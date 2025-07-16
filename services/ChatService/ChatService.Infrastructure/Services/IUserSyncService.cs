using ChatService.Domain.Entities;

namespace ChatService.Infrastructure.Services
{
    public interface IUserSyncService
    {
        Task<ChatUser?> SyncUserAsync(string userId);
        Task<ChatUser?> SyncUserByAccountIdAsync(string accountId);
        Task<List<ChatUser>> SyncAllUsersAsync();
        Task<bool> UpdateUserStatusAsync(string userId, bool isOnline, DateTime? lastSeenAt = null);
        Task<ChatUser?> GetChatUserAsync(string userId);
        Task<ChatUser?> GetChatUserByAccountIdAsync(string accountId);
        Task<List<ChatUser>> GetOnlineUsersAsync();
        Task<bool> DeleteUserAsync(string userId);
        Task<List<ChatUser>> GetAllAdminsAsync();
    }
} 