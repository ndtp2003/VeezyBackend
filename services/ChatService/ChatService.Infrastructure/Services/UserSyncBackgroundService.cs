using ChatService.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ChatService.Infrastructure.Services
{
    public class UserSyncBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<UserSyncBackgroundService> _logger;
        private readonly TimeSpan _syncInterval = TimeSpan.FromMinutes(30); // Đồng bộ mỗi 30 phút

        public UserSyncBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<UserSyncBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("UserSyncBackgroundService is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SyncUsersAsync();
                    await Task.Delay(_syncInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("UserSyncBackgroundService is stopping.");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred while syncing users.");
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // Retry after 5 minutes
                }
            }
        }

        private async Task SyncUsersAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var userSyncService = scope.ServiceProvider.GetRequiredService<IUserSyncService>();

            _logger.LogInformation("Starting user sync...");
            
            var syncedUsers = await userSyncService.SyncAllUsersAsync();
            
            _logger.LogInformation("User sync completed. Synced {Count} users.", syncedUsers.Count);
        }
    }
} 