using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;
using TicketService.Application.Interfaces;

namespace TicketService.Infrastructure.Services
{
    /// <summary>
    /// Hosted Service tự động enable withdrawal cho các event đã kết thúc
    /// </summary>
    public class WithdrawalEnableHostedService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<WithdrawalEnableHostedService> _logger;
        private readonly TimeSpan _interval;

        public WithdrawalEnableHostedService(
            IServiceProvider serviceProvider,
            ILogger<WithdrawalEnableHostedService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _interval = TimeSpan.FromHours(1); // Chạy mỗi 1 giờ
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("WithdrawalEnableHostedService started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PerformEnableWithdrawalAsync();
                    await Task.Delay(_interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in WithdrawalEnableHostedService");
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
            }

            _logger.LogInformation("WithdrawalEnableHostedService stopped");
        }

        private async Task PerformEnableWithdrawalAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var fundService = scope.ServiceProvider.GetRequiredService<IFundService>();
            var backgroundJobService = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();
            var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService.Application.Interfaces.INotificationService>();

            try
            {
                _logger.LogDebug("Starting scheduled enable withdrawal for completed events");
                var jobId = await backgroundJobService.LogJobStartAsync(
                    "EnableWithdrawalForCompletedEvents",
                    "Scheduled enable withdrawal for completed events"
                );

                var result = await fundService.EnableWithdrawalForCompletedEventsAsync();

                await backgroundJobService.LogJobCompletedAsync(
                    jobId,
                    result.Success,
                    $"Enabled withdrawal for {result.Data} completed events"
                );

                if (result.Success && result.Data > 0)
                {
                    _logger.LogInformation("Enabled withdrawal for {Count} completed events", result.Data);
                    // Gửi notification realtime cho event manager
                    await notificationService.SendEventManagerNotificationAsync(
                        Guid.Empty, // Nếu có thể lấy eventManagerId, hãy truyền đúng, còn không thì truyền Guid.Empty
                        "Event Fund Open for Withdrawal",
                        $"There is {result.Data} event has ended and fund has been opened for automatic withdrawal.",
                        SharedPref.Enums.NotificationType.EventManagerUpdateEvent,
                        "/event-funds" // Đường dẫn frontend cần điều hướng
                    );
                }
                else
                {
                    _logger.LogDebug("No completed events found for withdrawal enable");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during scheduled enable withdrawal");
            }
        }
    }
}
