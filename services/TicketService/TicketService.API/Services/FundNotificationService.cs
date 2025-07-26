using Data.Mongo.Entities;
using Microsoft.AspNetCore.SignalR;
using TicketService.API.Hubs;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;

namespace TicketService.API.Services;

public class FundNotificationService : IFundNotificationService
{
    private readonly IHubContext<FundHub> _fundHubContext;
    private readonly ILogger<FundNotificationService> _logger;

    public FundNotificationService(IHubContext<FundHub> fundHubContext, ILogger<FundNotificationService> logger)
    {
        _fundHubContext = fundHubContext;
        _logger = logger;
    }

    public async Task NotifyFundCreated(Guid eventId, EventFund fund)
    {
        try
        {
            await _fundHubContext.Clients.All.SendAsync("OnFundCreated", new
            {
                EventId = eventId,
                Fund = fund,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Fund creation notification sent for event {EventId}", eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending fund creation notification for event {EventId}", eventId);
        }
    }

    public async Task NotifyBalanceUpdated(Guid eventId, decimal newBalance, decimal totalRevenue)
    {
        try
        {
            await _fundHubContext.Clients.All.SendAsync("OnBalanceUpdated", new
            {
                EventId = eventId,
                NewBalance = newBalance,
                TotalRevenue = totalRevenue,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Balance update notification sent for event {EventId}", eventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending balance update notification for event {EventId}", eventId);
        }
    }

    public async Task NotifyWithdrawalRequested(Guid eventId, Guid userId, WithdrawalRequestDto request)
    {
        try
        {
            // Notify admins about new withdrawal request
            await _fundHubContext.Clients.Group("admin_fund_updates").SendAsync("OnWithdrawalRequested", new
            {
                EventId = eventId,
                UserId = userId,
                Request = request,
                Timestamp = DateTime.UtcNow
            });

            // Notify the specific user
            await _fundHubContext.Clients.Group($"user_{userId}").SendAsync("OnWithdrawalStatusUpdated", new
            {
                EventId = eventId,
                Status = "Requested",
                Request = request,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Withdrawal request notification sent for event {EventId} by user {UserId}", eventId, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending withdrawal request notification for event {EventId}", eventId);
        }
    }

    public async Task NotifyWithdrawalApproved(Guid eventId, Guid userId, Guid transactionId)
    {
        try
        {
            // Notify the specific user
            await _fundHubContext.Clients.Group($"user_{userId}").SendAsync("OnWithdrawalApproved", new
            {
                EventId = eventId,
                TransactionId = transactionId,
                Timestamp = DateTime.UtcNow
            });

            // Notify admins
            await _fundHubContext.Clients.Group("admin_fund_updates").SendAsync("OnWithdrawalStatusChanged", new
            {
                EventId = eventId,
                UserId = userId,
                TransactionId = transactionId,
                Status = "Approved",
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Withdrawal approval notification sent for transaction {TransactionId}", transactionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending withdrawal approval notification for transaction {TransactionId}", transactionId);
        }
    }

    public async Task NotifyWithdrawalRejected(Guid eventId, Guid userId, Guid transactionId, string reason)
    {
        try
        {
            // Notify the specific user
            await _fundHubContext.Clients.Group($"user_{userId}").SendAsync("OnWithdrawalRejected", new
            {
                EventId = eventId,
                TransactionId = transactionId,
                Reason = reason,
                Timestamp = DateTime.UtcNow
            });

            // Notify admins
            await _fundHubContext.Clients.Group("admin_fund_updates").SendAsync("OnWithdrawalStatusChanged", new
            {
                EventId = eventId,
                UserId = userId,
                TransactionId = transactionId,
                Status = "Rejected",
                Reason = reason,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Withdrawal rejection notification sent for transaction {TransactionId}", transactionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending withdrawal rejection notification for transaction {TransactionId}", transactionId);
        }
    }

    public async Task NotifyPaymentConfirmed(Guid eventId, Guid userId, Guid transactionId)
    {
        try
        {
            // Notify the specific user
            await _fundHubContext.Clients.Group($"user_{userId}").SendAsync("OnPaymentConfirmed", new
            {
                EventId = eventId,
                TransactionId = transactionId,
                Timestamp = DateTime.UtcNow
            });

            // Notify admins
            await _fundHubContext.Clients.Group("admin_fund_updates").SendAsync("OnWithdrawalStatusChanged", new
            {
                EventId = eventId,
                UserId = userId,
                TransactionId = transactionId,
                Status = "PaymentConfirmed",
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Payment confirmation notification sent for transaction {TransactionId}", transactionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending payment confirmation notification for transaction {TransactionId}", transactionId);
        }
    }

    public async Task NotifyWithdrawalStatusChanged(Guid eventId, Guid userId, string status)
    {
        try
        {
            await _fundHubContext.Clients.Group($"user_{userId}").SendAsync("OnWithdrawalStatusUpdated", new
            {
                EventId = eventId,
                Status = status,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Withdrawal status change notification sent for event {EventId} user {UserId}", eventId, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending withdrawal status change notification for event {EventId}", eventId);
        }
    }

    public async Task NotifyPlatformStatisticsUpdated(PlatformStatisticsDto statistics)
    {
        try
        {
            await _fundHubContext.Clients.Group("admin_fund_updates").SendAsync("OnPlatformStatisticsUpdated", new
            {
                Statistics = statistics,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("Platform statistics update notification sent");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending platform statistics update notification");
        }
    }
}
