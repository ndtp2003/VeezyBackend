using Data.Mongo;
using Data.Mongo.Entities;
using IdentityService.Application.Interfaces;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace IdentityService.Infrastructure.Services;

/// <summary>
/// Service để manage online status của users với 10 phút timeout
/// </summary>
public class OnlineStatusService : IOnlineStatusService
{
    private readonly MongoDbContext _mongoContext;
    private readonly IMongoCollection<Account> _accounts;
    private readonly ILogger<OnlineStatusService> _logger;
    private readonly TimeSpan _offlineThreshold;

    public OnlineStatusService(
        MongoDbContext mongoContext,
        ILogger<OnlineStatusService> logger)
    {
        _mongoContext = mongoContext;
        _accounts = mongoContext.GetCollection<Account>("Accounts");
        _logger = logger;
        _offlineThreshold = TimeSpan.FromMinutes(5); // ✅ Đổi từ 10 phút xuống 5 phút để test
    }

    /// <summary>
    /// Update LastActiveAt khi user có activity (middleware sẽ gọi)
    /// </summary>
    public async Task<bool> UpdateLastActiveAsync(string accountId)
    {
        try
        {
            if (string.IsNullOrEmpty(accountId) || !Guid.TryParse(accountId, out var accountGuid))
                return false;

            var now = DateTime.UtcNow;
            
            var update = Builders<Account>.Update
                .Set(a => a.LastActiveAt, now)
                .Set(a => a.IsOnline, true); // ✅ Set online khi có activity

            var result = await _accounts.UpdateOneAsync(
                a => a.AccountId == accountGuid,
                update
            );

            if (result.ModifiedCount > 0)
            {
                _logger.LogDebug("Updated last active for account {AccountId}", accountId);
                return true;
            }

            _logger.LogWarning("Account {AccountId} not found for activity update", accountId);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating last active for account {AccountId}", accountId);
            return false;
        }
    }

    /// <summary>
    /// Kiểm tra user có online không (dựa trên LastActiveAt)
    /// </summary>
    public async Task<bool> IsUserOnlineAsync(string accountId)
    {
        try
        {
            if (string.IsNullOrEmpty(accountId) || !Guid.TryParse(accountId, out var accountGuid))
                return false;

            var account = await _accounts.Find(a => a.AccountId == accountGuid).FirstOrDefaultAsync();
            if (account == null)
                return false;

            var isOnline = DateTime.UtcNow - account.LastActiveAt <= _offlineThreshold;
            
            // Update IsOnline status nếu khác với database
            if (account.IsOnline != isOnline)
            {
                await SetOnlineStatusAsync(accountId, isOnline);
            }

            return isOnline;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking online status for account {AccountId}", accountId);
            return false;
        }
    }

    /// <summary>
    /// Set trạng thái online/offline cho user
    /// </summary>
    public async Task<bool> SetOnlineStatusAsync(string accountId, bool isOnline)
    {
        try
        {
            if (string.IsNullOrEmpty(accountId) || !Guid.TryParse(accountId, out var accountGuid))
                return false;

            var update = Builders<Account>.Update.Set(a => a.IsOnline, isOnline);

            var result = await _accounts.UpdateOneAsync(
                a => a.AccountId == accountGuid,
                update
            );

            if (result.ModifiedCount > 0)
            {
                _logger.LogDebug("Set online status {IsOnline} for account {AccountId}", isOnline, accountId);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting online status for account {AccountId}", accountId);
            return false;
        }
    }

    /// <summary>
    /// Cleanup offline users (users inactive > 10 phút)
    /// </summary>
    public async Task<int> CleanupOfflineUsersAsync()
    {
        try
        {
            var cutoffTime = DateTime.UtcNow - _offlineThreshold;

            var update = Builders<Account>.Update.Set(a => a.IsOnline, false);

            var filter = Builders<Account>.Filter.And(
                Builders<Account>.Filter.Eq(a => a.IsOnline, true),
                Builders<Account>.Filter.Lt(a => a.LastActiveAt, cutoffTime)
            );

            var result = await _accounts.UpdateManyAsync(filter, update);

            if (result.ModifiedCount > 0)
            {
                _logger.LogInformation("Set {Count} users to offline (inactive > {Minutes} minutes)", 
                    result.ModifiedCount, _offlineThreshold.TotalMinutes);
            }

            return (int)result.ModifiedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up offline users");
            return 0;
        }
    }

    /// <summary>
    /// Lấy danh sách users online
    /// </summary>
    public async Task<List<Account>> GetOnlineUsersAsync()
    {
        try
        {
            // Cleanup trước khi lấy danh sách
            await CleanupOfflineUsersAsync();

            return await _accounts
                .Find(a => a.IsOnline == true)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting online users");
            return new List<Account>();
        }
    }

    /// <summary>
    /// Lấy số lượng users online
    /// </summary>
    public async Task<int> GetOnlineUsersCountAsync()
    {
        try
        {
            // Cleanup trước khi đếm
            await CleanupOfflineUsersAsync();

            return (int)await _accounts.CountDocumentsAsync(a => a.IsOnline == true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting online users count");
            return 0;
        }
    }

    /// <summary>
    /// Force logout user (set offline và clear token)
    /// </summary>
    public async Task<bool> ForceLogoutAsync(string accountId, string reason = "Forced logout")
    {
        try
        {
            if (string.IsNullOrEmpty(accountId) || !Guid.TryParse(accountId, out var accountGuid))
                return false;

            var update = Builders<Account>.Update
                .Set(a => a.IsOnline, false)
                .Set(a => a.CurrentTokenId, null); // Clear current token

            var result = await _accounts.UpdateOneAsync(
                a => a.AccountId == accountGuid,
                update
            );

            if (result.ModifiedCount > 0)
            {
                _logger.LogInformation("Force logout account {AccountId}: {Reason}", accountId, reason);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error force logout account {AccountId}", accountId);
            return false;
        }
    }
} 