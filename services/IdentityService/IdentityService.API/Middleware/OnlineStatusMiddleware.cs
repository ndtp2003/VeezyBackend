using IdentityService.Application.Interfaces;
using System.Security.Claims;

namespace IdentityService.API.Middleware;

/// <summary>
/// Middleware để update online status cho mỗi authenticated request
/// </summary>
public class OnlineStatusMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<OnlineStatusMiddleware> _logger;

    public OnlineStatusMiddleware(RequestDelegate next, ILogger<OnlineStatusMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IOnlineStatusService onlineStatusService)
    {
        try
        {
            // Chỉ update cho authenticated users
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var accountId = GetAccountIdFromClaims(context.User);
                
                if (!string.IsNullOrEmpty(accountId))
                {
                    // Update LastActiveAt và set IsOnline = true
                    // Fire and forget - không block request
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await onlineStatusService.UpdateLastActiveAsync(accountId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to update online status for account {AccountId}", accountId);
                        }
                    });
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in OnlineStatusMiddleware");
        }

        // Tiếp tục với request pipeline
        await _next(context);
    }

    /// <summary>
    /// Extract AccountId từ JWT claims
    /// </summary>
    private string? GetAccountIdFromClaims(ClaimsPrincipal user)
    {
        // Thử các claim types phổ biến
        var accountId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                       user.FindFirst("sub")?.Value ??
                       user.FindFirst("accountId")?.Value ??
                       user.FindFirst("account_id")?.Value;

        return accountId;
    }
}

/// <summary>
/// Extension method để register middleware
/// </summary>
public static class OnlineStatusMiddlewareExtensions
{
    public static IApplicationBuilder UseOnlineStatusTracking(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<OnlineStatusMiddleware>();
    }
} 