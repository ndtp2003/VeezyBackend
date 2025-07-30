using Data.Mongo.Entities;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.DTOs.Requests;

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
        Task<ApiResponse<PaginatedResponseDto<FundTransaction>>> GetFundTransactionsAsync(Guid eventId, PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<FundTransaction>>> GetPendingWithdrawalsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetPendingWithdrawalsWithDetailsAsync(WithdrawalFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetProcessingWithdrawalsWithDetailsAsync(WithdrawalFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetAllWithdrawalRequestsWithDetailsAsync(WithdrawalFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetSuccessfulWithdrawalsWithDetailsAsync(WithdrawalFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetRejectWithdrawalsWithDetailsAsync(WithdrawalFilterDto filter);
        Task<ApiResponse<PlatformStatisticsDto>> GetPlatformStatisticsAsync();

        // Admin Operations
        Task<ApiResponse<PaginatedResponseDto<EventFund>>> GetAllEventFundsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<bool>> UpdatePlatformFeeRateAsync(Guid eventId, decimal newFeeRate);
        Task<ApiResponse<int>> EnableWithdrawalForCompletedEventsAsync(); // Auto-enable withdrawal for events that have ended
        Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetWithdrawalsByUserIdAsync(Guid userId, PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetWithdrawalsByEventIdAsync(Guid eventId, PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventFund>>> GetFundsByUserIdAsync(Guid userId, PaginationRequestDto pagination);
    }
} 