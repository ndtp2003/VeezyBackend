using Data.Mongo;
using Data.Mongo.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using SharedPref.Enums;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;

namespace TicketService.Infrastructure.Services;

/// <summary>
/// Service để xử lý rollback các operations khi payment thất bại
/// </summary>
public class PaymentRollbackService : IPaymentRollbackService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ITicketRepository _ticketRepository;
    private readonly IBackgroundJobService _backgroundJobService;
    private readonly MongoDbContext _mongoContext;
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<PaymentRollbackService> _logger;

    public PaymentRollbackService(
        IOrderRepository orderRepository,
        ITicketRepository ticketRepository,
        IBackgroundJobService backgroundJobService,
        MongoDbContext mongoContext,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<PaymentRollbackService> logger)
    {
        _orderRepository = orderRepository;
        _ticketRepository = ticketRepository;
        _backgroundJobService = backgroundJobService;
        _mongoContext = mongoContext;
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<bool> RollbackFailedPaymentAsync(string orderId, string reason)
    {
        try
        {
            _logger.LogInformation("Starting rollback for failed payment. OrderId: {OrderId}, Reason: {Reason}", 
                orderId, reason);

            var rollbackSteps = new List<string>();
            
            // Step 1: Restore inventory
            var inventoryRestored = await RestoreInventoryAsync(orderId);
            if (inventoryRestored)
            {
                rollbackSteps.Add("inventory_restored");
            }

            // Step 2: Restore discount usage
            var discountRestored = await RestoreDiscountUsageAsync(orderId);
            if (discountRestored)
            {
                rollbackSteps.Add("discount_restored");
            }

            // Step 3: Update order status to Failed
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order != null)
            {
                order.OrderStatus = TicketOrderStatus.Failed;
                order.UpdatedAt = DateTime.UtcNow;
                order.FailureReason = reason;
                await _orderRepository.UpdateAsync(order);
                rollbackSteps.Add("order_status_updated");
            }

            // Step 4: Log rollback activity
            await LogRollbackActivityAsync(
                orderId, 
                "failed_payment", 
                reason, 
                true, 
                $"Completed steps: {string.Join(", ", rollbackSteps)}"
            );

            _logger.LogInformation("Successfully completed rollback for failed payment. OrderId: {OrderId}", orderId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during rollback for failed payment. OrderId: {OrderId}", orderId);
            
            await LogRollbackActivityAsync(
                orderId, 
                "failed_payment", 
                reason, 
                false, 
                $"Error: {ex.Message}"
            );
            
            return false;
        }
    }

    public async Task<bool> RollbackTicketGenerationFailureAsync(string orderId, string paymentId, string reason)
    {
        try
        {
            _logger.LogWarning("CRITICAL: Starting rollback for ticket generation failure after successful payment. " +
                              "OrderId: {OrderId}, PaymentId: {PaymentId}, Reason: {Reason}", 
                              orderId, paymentId, reason);

            var rollbackSteps = new List<string>();

            // NOTE: Đây là trường hợp nghiêm trọng vì user đã trả tiền
            // Chúng ta KHÔNG rollback payment mà sẽ:
            // 1. Mark order cho manual review
            // 2. Log critical error cho admin
            // 3. Có thể gửi notification cho customer service

            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order != null)
            {
                order.OrderStatus = TicketOrderStatus.PaymentSuccessButTicketFailed;
                order.UpdatedAt = DateTime.UtcNow;
                order.FailureReason = reason;
                await _orderRepository.UpdateAsync(order);
                rollbackSteps.Add("order_marked_for_review");
            }

            // Log critical issue cho admin
            await LogRollbackActivityAsync(
                orderId,
                "ticket_generation_failure",
                reason,
                true,
                $"CRITICAL: Payment successful but ticket generation failed. " +
                $"PaymentId: {paymentId}. Manual intervention required. " +
                $"Steps: {string.Join(", ", rollbackSteps)}"
            );

            _logger.LogCritical("CRITICAL: Ticket generation failed after successful payment. " +
                               "OrderId: {OrderId}, PaymentId: {PaymentId}. Manual intervention required.", 
                               orderId, paymentId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during rollback for ticket generation failure. OrderId: {OrderId}", orderId);
            
            await LogRollbackActivityAsync(
                orderId,
                "ticket_generation_failure",
                reason,
                false,
                $"Error during rollback: {ex.Message}"
            );
            
            return false;
        }
    }

    public async Task<bool> RollbackPartialPaymentAsync(string orderId, List<string> completedSteps, string reason)
    {
        try
        {
            _logger.LogInformation("Starting partial payment rollback. OrderId: {OrderId}, Steps: {Steps}, Reason: {Reason}",
                orderId, string.Join(", ", completedSteps), reason);

            var rollbackResults = new List<string>();

            // Rollback các bước đã completed theo thứ tự ngược lại
            foreach (var step in completedSteps.AsEnumerable().Reverse())
            {
                switch (step.ToLower())
                {
                    case "attendance_created":
                        var attendanceRollback = await RollbackSideEffectsAsync(orderId);
                        if (attendanceRollback) rollbackResults.Add("attendance_removed");
                        break;

                    case "sold_tickets_updated":
                        // This will be handled in RollbackSideEffectsAsync
                        break;

                    case "revenue_added":
                        // Revenue rollback would need FundService integration
                        _logger.LogWarning("Revenue rollback not implemented yet for OrderId: {OrderId}", orderId);
                        rollbackResults.Add("revenue_rollback_pending");
                        break;

                    case "inventory_reduced":
                        var inventoryRollback = await RestoreInventoryAsync(orderId);
                        if (inventoryRollback) rollbackResults.Add("inventory_restored");
                        break;

                    case "discount_used":
                        var discountRollback = await RestoreDiscountUsageAsync(orderId);
                        if (discountRollback) rollbackResults.Add("discount_restored");
                        break;
                }
            }

            // Update order status
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order != null)
            {
                order.OrderStatus = TicketOrderStatus.Failed;
                order.UpdatedAt = DateTime.UtcNow;
                order.FailureReason = reason;
                await _orderRepository.UpdateAsync(order);
                rollbackResults.Add("order_status_updated");
            }

            await LogRollbackActivityAsync(
                orderId,
                "partial_payment",
                reason,
                true,
                $"Original steps: {string.Join(", ", completedSteps)}. " +
                $"Rollback results: {string.Join(", ", rollbackResults)}"
            );

            _logger.LogInformation("Successfully completed partial payment rollback. OrderId: {OrderId}", orderId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during partial payment rollback. OrderId: {OrderId}", orderId);
            
            await LogRollbackActivityAsync(
                orderId,
                "partial_payment",
                reason,
                false,
                $"Error: {ex.Message}"
            );
            
            return false;
        }
    }

    public async Task<bool> RestoreInventoryAsync(string orderId)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
            {
                _logger.LogWarning("Order not found for inventory restore. OrderId: {OrderId}", orderId);
                return false;
            }

            var restoredCount = 0;

            foreach (var item in order.Items)
            {
                var ticket = await _ticketRepository.GetByIdAsync(item.TicketId);
                if (ticket != null)
                {
                    // Restore inventory: increase available, decrease sold
                    ticket.QuantityAvailable += item.Quantity;
                    ticket.QuantitySold -= item.Quantity;
                    
                    // Ensure non-negative values
                    if (ticket.QuantitySold < 0) ticket.QuantitySold = 0;
                    
                    await _ticketRepository.UpdateAsync(ticket);
                    restoredCount++;
                    
                    _logger.LogDebug("Restored inventory for ticket {TicketId}: +{Quantity} available, -{Quantity} sold",
                        item.TicketId, item.Quantity, item.Quantity);
                }
            }

            _logger.LogInformation("Successfully restored inventory for {RestoredCount} tickets. OrderId: {OrderId}",
                restoredCount, orderId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring inventory for OrderId: {OrderId}", orderId);
            return false;
        }
    }

    public async Task<bool> RestoreDiscountUsageAsync(string orderId)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null || string.IsNullOrEmpty(order.DiscountCode))
            {
                _logger.LogDebug("No discount to restore for OrderId: {OrderId}", orderId);
                return true; // No discount used, nothing to restore
            }

            var discount = await _orderRepository.GetDiscountByCodeAsync(order.DiscountCode);
            if (discount != null)
            {
                // Restore discount usage count
                discount.UsedCount -= 1;
                
                // Ensure non-negative value
                if (discount.UsedCount < 0) discount.UsedCount = 0;
                
                await _orderRepository.UpdateDiscountAsync(discount);
                
                _logger.LogInformation("Successfully restored discount usage. DiscountCode: {DiscountCode}, UsedCount: {UsedCount}",
                    order.DiscountCode, discount.UsedCount);
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring discount usage for OrderId: {OrderId}", orderId);
            return false;
        }
    }

    public async Task<bool> RollbackSideEffectsAsync(string orderId)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
            {
                _logger.LogWarning("Order not found for side effects rollback. OrderId: {OrderId}", orderId);
                return false;
            }

            var rollbackResults = new List<string>();

            // 1. Remove customer attendance
            try
            {
                var attendanceFilter = Builders<Attendance>.Filter.And(
                    Builders<Attendance>.Filter.Eq(a => a.EventId, order.EventId),
                    Builders<Attendance>.Filter.Eq(a => a.AccountId, order.CustomerId)
                );

                var deleteResult = await _mongoContext.Attendances.DeleteOneAsync(attendanceFilter);
                if (deleteResult.DeletedCount > 0)
                {
                    rollbackResults.Add("attendance_removed");
                    _logger.LogDebug("Removed customer attendance for EventId: {EventId}, CustomerId: {CustomerId}",
                        order.EventId, order.CustomerId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to remove customer attendance for OrderId: {OrderId}", orderId);
            }

            // 2. Decrement sold tickets count for event
            try
            {
                var totalTickets = order.Items?.Sum(item => item.Quantity) ?? 0;
                if (totalTickets > 0)
                {
                    var decrementResult = await DecrementEventSoldTicketsAsync(order.EventId, totalTickets);
                    if (decrementResult)
                    {
                        rollbackResults.Add("sold_tickets_decremented");
                        _logger.LogDebug("Decremented sold tickets count by {Tickets} for EventId: {EventId}",
                            totalTickets, order.EventId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to decrement sold tickets count for OrderId: {OrderId}", orderId);
            }

            _logger.LogInformation("Completed side effects rollback for OrderId: {OrderId}. Results: {Results}",
                orderId, string.Join(", ", rollbackResults));

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during side effects rollback for OrderId: {OrderId}", orderId);
            return false;
        }
    }

    public async Task LogRollbackActivityAsync(string orderId, string rollbackType, string reason, bool success, string? details = null)
    {
        try
        {
            // Sử dụng BackgroundJobService để log rollback activities
            var jobDescription = $"Rollback activity for Order {orderId}";
            
            var jobId = await _backgroundJobService.LogJobStartAsync(
                $"Rollback_{rollbackType}",
                jobDescription,
                BackgroundJobType.Triggered,
                "PaymentRollbackService"
            );

            await _backgroundJobService.LogJobCompletedAsync(
                jobId,
                success,
                $"OrderId: {orderId}, Type: {rollbackType}, Reason: {reason}, Details: {details ?? "None"}"
            );

            _logger.LogInformation("Logged rollback activity. OrderId: {OrderId}, Type: {Type}, Success: {Success}",
                orderId, rollbackType, success);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging rollback activity for OrderId: {OrderId}", orderId);
        }
    }

    private async Task<bool> DecrementEventSoldTicketsAsync(string eventId, int decrementAmount)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var eventServiceUrl = _configuration["EventService:BaseUrl"] ?? "http://localhost:5001";
            
            // Gọi API để decrement sold tickets count
            var response = await client.PostAsync(
                $"{eventServiceUrl}/api/event/{eventId}/decrement-sold-tickets?decrementAmount={decrementAmount}",
                null
            );

            if (response.IsSuccessStatusCode)
            {
                _logger.LogDebug("Successfully decremented sold tickets count for event {EventId} by {Amount}",
                    eventId, decrementAmount);
                return true;
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Failed to decrement sold tickets count for event {EventId}: {Error}",
                    eventId, errorContent);
                return false;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error decrementing sold tickets count for event {EventId}", eventId);
            return false;
        }
    }
} 