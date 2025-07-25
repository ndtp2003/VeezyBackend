using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using Microsoft.Extensions.Logging;

namespace Gateway.Hubs;

public class MobileNotificationHub : Hub
{
    private readonly MongoDbContext _mongoDbContext;
    private readonly ILogger<MobileNotificationHub> _logger;

    public MobileNotificationHub(MongoDbContext mongoDbContext, ILogger<MobileNotificationHub> logger)
    {
        _mongoDbContext = mongoDbContext;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        try
        {
            var accountIdStr = Context.User?.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(accountIdStr) && Guid.TryParse(accountIdStr, out var accountId))
            {
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{user.UserId}");
                    _logger.LogInformation($"[MobileNotificationHub] ConnectionId {Context.ConnectionId} joined group User_{user.UserId}");
                }
                else
                {
                    _logger.LogWarning($"[MobileNotificationHub] No user found for accountId {accountId}");
                }
            }
            else
            {
                _logger.LogWarning($"[MobileNotificationHub] Invalid or missing accountId in claims for ConnectionId {Context.ConnectionId}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"[MobileNotificationHub] Error in OnConnectedAsync for ConnectionId {Context.ConnectionId}");
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        try
        {
            var accountIdStr = Context.User?.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(accountIdStr) && Guid.TryParse(accountIdStr, out var accountId))
            {
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{user.UserId}");
                    _logger.LogInformation($"[MobileNotificationHub] ConnectionId {Context.ConnectionId} left group User_{user.UserId}");
                }
                else
                {
                    _logger.LogWarning($"[MobileNotificationHub] No user found for accountId {accountId} on disconnect");
                }
            }
            else
            {
                _logger.LogWarning($"[MobileNotificationHub] Invalid or missing accountId in claims for disconnect ConnectionId {Context.ConnectionId}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"[MobileNotificationHub] Error in OnDisconnectedAsync for ConnectionId {Context.ConnectionId}");
        }
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinUserGroup(string userId)
    {
        try
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
            _logger.LogInformation($"[MobileNotificationHub] ConnectionId {Context.ConnectionId} joined group User_{userId} via JoinUserGroup");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"[MobileNotificationHub] Error in JoinUserGroup for ConnectionId {Context.ConnectionId}, userId {userId}");
        }
    }

    public async Task LeaveUserGroup(string userId)
    {
        try
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{userId}");
            _logger.LogInformation($"[MobileNotificationHub] ConnectionId {Context.ConnectionId} left group User_{userId} via LeaveUserGroup");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"[MobileNotificationHub] Error in LeaveUserGroup for ConnectionId {Context.ConnectionId}, userId {userId}");
        }
    }
} 