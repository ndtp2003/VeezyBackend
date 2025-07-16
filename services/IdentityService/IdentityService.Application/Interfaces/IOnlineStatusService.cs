using Data.Mongo.Entities;

namespace IdentityService.Application.Interfaces;

/// <summary>
/// Interface để manage online status của users
/// </summary>
public interface IOnlineStatusService
{
    /// <summary>
    /// Update LastActiveAt khi user có activity
    /// </summary>
    Task<bool> UpdateLastActiveAsync(string accountId);

    /// <summary>
    /// Kiểm tra user có online không (dựa trên LastActiveAt và 10 phút threshold)
    /// </summary>
    Task<bool> IsUserOnlineAsync(string accountId);

    /// <summary>
    /// Set trạng thái online/offline cho user
    /// </summary>
    Task<bool> SetOnlineStatusAsync(string accountId, bool isOnline);

    /// <summary>
    /// Cleanup offline users (users inactive > 10 phút)
    /// </summary>
    Task<int> CleanupOfflineUsersAsync();

    /// <summary>
    /// Lấy danh sách users online
    /// </summary>
    Task<List<Account>> GetOnlineUsersAsync();

    /// <summary>
    /// Lấy số lượng users online
    /// </summary>
    Task<int> GetOnlineUsersCountAsync();

    /// <summary>
    /// Force logout user (set offline và clear token)
    /// </summary>
    Task<bool> ForceLogoutAsync(string accountId, string reason = "Forced logout");
} 