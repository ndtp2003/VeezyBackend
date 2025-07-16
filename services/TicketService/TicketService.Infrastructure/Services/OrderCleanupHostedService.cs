using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TicketService.Application.Interfaces;

namespace TicketService.Infrastructure.Services;

/// <summary>
/// Hosted Service để cleanup expired orders tự động trong production 24/24
/// </summary>
public class OrderCleanupHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OrderCleanupHostedService> _logger;
    private readonly TimeSpan _cleanupInterval;

    public OrderCleanupHostedService(
        IServiceProvider serviceProvider,
        ILogger<OrderCleanupHostedService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _cleanupInterval = TimeSpan.FromMinutes(5); // ✅ Chạy mỗi 5 phút
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OrderCleanupHostedService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PerformCleanupAsync();
                
                // Đợi 5 phút trước lần cleanup tiếp theo
                await Task.Delay(_cleanupInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when cancellation is requested
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in OrderCleanupHostedService");
                
                // Đợi 1 phút trước khi retry khi có lỗi
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }

        _logger.LogInformation("OrderCleanupHostedService stopped");
    }

    private async Task PerformCleanupAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var cleanupService = scope.ServiceProvider.GetRequiredService<IOrderCleanupService>();
        var backgroundJobService = scope.ServiceProvider.GetRequiredService<IBackgroundJobService>();

        try
        {
            _logger.LogDebug("Starting scheduled cleanup of expired orders");

            // Ghi log bắt đầu background job
            var jobId = await backgroundJobService.LogJobStartAsync(
                "OrderCleanup", 
                "Scheduled cleanup of expired orders"
            );

            // Thực hiện cleanup
            var cleanedCount = await cleanupService.CleanupExpiredOrdersAsync();

            // Ghi log kết thúc thành công
            await backgroundJobService.LogJobCompletedAsync(
                jobId, 
                true, 
                $"Successfully cleaned up {cleanedCount} expired orders"
            );

            if (cleanedCount > 0)
            {
                _logger.LogInformation("Scheduled cleanup completed: {CleanedCount} orders processed", cleanedCount);
            }
            else
            {
                _logger.LogDebug("Scheduled cleanup completed: No expired orders found");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during scheduled cleanup");
            
            // Ghi log lỗi vào background job
            // Note: jobId might not be available if LogJobStartAsync failed
            // We'll handle this in the background job service
        }
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OrderCleanupHostedService is stopping");
        await base.StopAsync(stoppingToken);
    }
} 