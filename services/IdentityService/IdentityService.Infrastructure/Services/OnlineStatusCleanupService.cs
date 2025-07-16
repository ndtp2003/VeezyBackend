using IdentityService.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IdentityService.Infrastructure.Services;

/// <summary>
/// HostedService để tự động cleanup offline users mỗi 2 phút
/// </summary>
public class OnlineStatusCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<OnlineStatusCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval;

    public OnlineStatusCleanupService(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<OnlineStatusCleanupService> logger)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        _cleanupInterval = TimeSpan.FromMinutes(2); // Cleanup mỗi 2 phút
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OnlineStatus Cleanup Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupOfflineUsersAsync();
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("OnlineStatus Cleanup Service is stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in OnlineStatus Cleanup Service");
                
                // Wait a bit before retrying if error occurs
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }

    private async Task CleanupOfflineUsersAsync()
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var onlineStatusService = scope.ServiceProvider.GetRequiredService<IOnlineStatusService>();

            var cleanedCount = await onlineStatusService.CleanupOfflineUsersAsync();

            if (cleanedCount > 0)
            {
                _logger.LogInformation("Cleaned up {Count} offline users (inactive > 5 minutes)", cleanedCount);
            }
            else
            {
                _logger.LogDebug("No offline users to cleanup");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup offline users");
        }
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OnlineStatus Cleanup Service is stopping");
        await base.StopAsync(stoppingToken);
    }
} 