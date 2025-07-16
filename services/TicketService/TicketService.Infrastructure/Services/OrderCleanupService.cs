using Data.Mongo.Entities;
using Microsoft.Extensions.Logging;
using SharedPref.Enums;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;

namespace TicketService.Infrastructure.Services;

public class OrderCleanupService : IOrderCleanupService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ITicketRepository _ticketRepository;
    private readonly ILogger<OrderCleanupService> _logger;

    public OrderCleanupService(
        IOrderRepository orderRepository,
        ITicketRepository ticketRepository,
        ILogger<OrderCleanupService> logger)
    {
        _orderRepository = orderRepository;
        _ticketRepository = ticketRepository;
        _logger = logger;
    }

    /// <summary>
    /// Cleanup expired orders và restore inventory + discount usage
    /// </summary>
    public async Task<int> CleanupExpiredOrdersAsync()
    {
        try
        {
            _logger.LogInformation("Starting cleanup of expired orders");
            
            // 1. Tìm tất cả expired pending orders
            var expiredOrders = await _orderRepository.GetExpiredPendingOrdersAsync();
            
            if (!expiredOrders.Any())
            {
                _logger.LogInformation("No expired orders found");
                return 0;
            }

            _logger.LogInformation("Found {Count} expired orders to cleanup", expiredOrders.Count);

            int cleanedCount = 0;
            foreach (var order in expiredOrders)
            {
                try
                {
                    await CleanupSingleOrderAsync(order);
                    cleanedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to cleanup order {OrderId}", order.OrderId);
                }
            }

            _logger.LogInformation("Successfully cleaned up {CleanedCount}/{TotalCount} expired orders", 
                cleanedCount, expiredOrders.Count);

            return cleanedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during expired orders cleanup");
            return 0;
        }
    }

    /// <summary>
    /// Cleanup expired orders cho 1 event cụ thể (dùng khi tạo order mới)
    /// </summary>
    public async Task<int> CleanupExpiredOrdersByEventAsync(string eventId)
    {
        try
        {
            _logger.LogInformation("Starting cleanup of expired orders for event {EventId}", eventId);
            
            var expiredOrders = await _orderRepository.GetExpiredPendingOrdersByEventAsync(eventId);
            
            if (!expiredOrders.Any())
            {
                _logger.LogDebug("No expired orders found for event {EventId}", eventId);
                return 0;
            }

            _logger.LogInformation("Found {Count} expired orders for event {EventId}", 
                expiredOrders.Count, eventId);

            int cleanedCount = 0;
            foreach (var order in expiredOrders)
            {
                try
                {
                    await CleanupSingleOrderAsync(order);
                    cleanedCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to cleanup order {OrderId} for event {EventId}", 
                        order.OrderId, eventId);
                }
            }

            _logger.LogInformation("Cleaned up {CleanedCount} expired orders for event {EventId}", 
                cleanedCount, eventId);

            return cleanedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during expired orders cleanup for event {EventId}", eventId);
            return 0;
        }
    }

    /// <summary>
    /// Cleanup 1 order cụ thể
    /// </summary>
    private async Task CleanupSingleOrderAsync(TicketOrder order)
    {
        _logger.LogDebug("Cleaning up expired order {OrderId}", order.OrderId);

        // 1. Restore inventory cho từng ticket trong order
        foreach (var item in order.Items)
        {
            await RestoreTicketInventoryAsync(item.TicketId, item.Quantity);
        }

        // 2. Restore discount usage nếu có
        if (!string.IsNullOrEmpty(order.DiscountCode))
        {
            await RestoreDiscountUsageAsync(order.DiscountCode, order.EventId);
        }

        // 3. Update order status thành Expired
        await _orderRepository.UpdateOrderStatusAsync(order.OrderId, "Expired");

        _logger.LogDebug("Successfully cleaned up order {OrderId}", order.OrderId);
    }

    /// <summary>
    /// Restore inventory cho 1 ticket type
    /// </summary>
    private async Task RestoreTicketInventoryAsync(string ticketId, int quantity)
    {
        try
        {
            var ticket = await _ticketRepository.GetByIdAsync(ticketId);
            if (ticket == null)
            {
                _logger.LogWarning("Ticket {TicketId} not found during inventory restore", ticketId);
                return;
            }

            // Restore availability và giảm sold count
            ticket.QuantityAvailable += quantity;
            ticket.QuantitySold -= quantity;

            // Đảm bảo không âm
            if (ticket.QuantitySold < 0) ticket.QuantitySold = 0;

            await _ticketRepository.UpdateAsync(ticket);

            _logger.LogDebug("Restored {Quantity} tickets for {TicketId}", quantity, ticketId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore inventory for ticket {TicketId}", ticketId);
            throw;
        }
    }

    /// <summary>
    /// Restore discount usage count
    /// </summary>
    private async Task RestoreDiscountUsageAsync(string discountCode, string eventId)
    {
        try
        {
            var discount = await _orderRepository.GetDiscountByCodeAsync(discountCode, eventId);
            if (discount == null)
            {
                _logger.LogWarning("Discount code {DiscountCode} not found during restore", discountCode);
                return;
            }

            // Giảm usage count
            discount.UsedCount -= 1;
            
            // Đảm bảo không âm
            if (discount.UsedCount < 0) discount.UsedCount = 0;

            await _orderRepository.UpdateDiscountAsync(discount);

            _logger.LogDebug("Restored discount usage for code {DiscountCode}", discountCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore discount usage for code {DiscountCode}", discountCode);
            throw;
        }
    }
} 