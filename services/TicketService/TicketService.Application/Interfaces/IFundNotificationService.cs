using Data.Mongo.Entities;
using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Interfaces;

public interface IFundNotificationService
{
    Task NotifyFundCreated(Guid eventId, EventFund fund);
    Task NotifyBalanceUpdated(Guid eventId, decimal newBalance, decimal totalRevenue);
    Task NotifyWithdrawalRequested(Guid eventId, Guid userId, WithdrawalRequestDto request);
    Task NotifyWithdrawalApproved(Guid eventId, Guid userId, Guid transactionId);
    Task NotifyWithdrawalRejected(Guid eventId, Guid userId, Guid transactionId, string reason);
    Task NotifyPaymentConfirmed(Guid eventId, Guid userId, Guid transactionId);
    Task NotifyWithdrawalStatusChanged(Guid eventId, Guid userId, string status);
    Task NotifyPlatformStatisticsUpdated(PlatformStatisticsDto statistics);
}
