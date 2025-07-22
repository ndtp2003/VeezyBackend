using Data.Mongo.Entities;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Interfaces
{
    public interface IFundService
    {
        // EventFund Operations
        Task<ApiResponse<EventFund>> CreateEventFundAsync(Guid eventId, Guid eventManagerId, decimal platformFeeRate = 0.01m);
        Task<ApiResponse<EventFund>> GetEventFundAsync(Guid eventId);
        Task<ApiResponse<bool>> EnableWithdrawalAsync(Guid eventId);
        Task<ApiResponse<bool>> DisableWithdrawalAsync(Guid eventId);

        // Fund Transaction Operations
        Task<ApiResponse<bool>> AddRevenueAsync(Guid eventId, string orderId, decimal amount, Guid customerId, string description);
        Task<ApiResponse<bool>> ProcessWithdrawalRequestAsync(Guid eventId, decimal amount, Guid requestedByAccountId, string? notes = null);
        Task<ApiResponse<bool>> ApproveWithdrawalAsync(Guid transactionId, Guid approvedByAccountId, string? notes = null); // Start processing
        Task<ApiResponse<bool>> ConfirmPaymentAsync(Guid transactionId, Guid confirmedByAccountId, string? notes = null); // Confirm money transferred
        Task<ApiResponse<bool>> RejectWithdrawalAsync(Guid transactionId, Guid rejectedByAccountId, string reason);

        // Fund Balance & Statistics
        Task<ApiResponse<decimal>> GetAvailableBalanceAsync(Guid eventId);
        Task<ApiResponse<decimal>> GetTotalRevenueAsync(Guid eventId);
        Task<ApiResponse<List<FundTransaction>>> GetFundTransactionsAsync(Guid eventId, int page = 1, int pageSize = 20);
        Task<ApiResponse<List<FundTransaction>>> GetPendingWithdrawalsAsync(int page = 1, int pageSize = 20);
        Task<ApiResponse<List<WithdrawalRequestDto>>> GetPendingWithdrawalsWithDetailsAsync(int page = 1, int pageSize = 20);
        Task<ApiResponse<List<WithdrawalRequestDto>>> GetProcessingWithdrawalsWithDetailsAsync(int page = 1, int pageSize = 20);
        Task<ApiResponse<List<WithdrawalRequestDto>>> GetAllWithdrawalRequestsWithDetailsAsync(int page = 1, int pageSize = 20);
        Task<ApiResponse<PlatformStatisticsDto>> GetPlatformStatisticsAsync();

        // Admin Operations
        Task<ApiResponse<List<EventFund>>> GetAllEventFundsAsync(int page = 1, int pageSize = 20);
        Task<ApiResponse<bool>> UpdatePlatformFeeRateAsync(Guid eventId, decimal newFeeRate);
        Task<ApiResponse<int>> EnableWithdrawalForCompletedEventsAsync(); // Auto-enable withdrawal for events that have ended
    }
} 