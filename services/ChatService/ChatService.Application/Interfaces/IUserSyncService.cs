using ChatService.Application.DTOs;
using ChatService.Domain.Entities;

namespace ChatService.Application.Interfaces
{
    public interface IUserSyncService
    {
        Task<ChatUser?> SyncUserAsync(string userId);
        Task<ChatUser?> SyncUserByAccountIdAsync(string accountId);
        Task<List<ChatUser>> SyncAllUsersAsync();
        Task<bool> UpdateUserStatusAsync(string userId, bool isOnline, DateTime? lastSeenAt = null);
        Task<bool> UpdateUserOnlineStatusAsync(string accountId, bool isOnline); // ✅ Thêm method để sync từ IdentityService
        Task<ChatUser?> GetChatUserAsync(string userId);
        Task<ChatUser?> GetChatUserByAccountIdAsync(string accountId);
        Task<List<ChatUser>> GetOnlineUsersAsync();
        Task<bool> DeleteUserAsync(string userId);
        Task<List<ChatUser>> GetAllAdminsAsync();
        
        // Admin methods
        Task<List<ChatUser>> GetOnlineUsersForAdminAsync();
        Task<int> GetTotalUsersCountAsync();
        Task<int> GetOnlineUsersCountAsync();
        Task<UserDto?> GetUserByIdAsync(string userId);
    }
}
