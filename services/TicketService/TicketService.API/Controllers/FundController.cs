using Data.Mongo.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using TicketService.Application.Common;
using TicketService.Application.Interfaces;
using TicketService.Application.DTOs.Responses;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
//[Authorize]
public class FundController : ControllerBase
{
    private readonly IFundService _fundService;

    public FundController(IFundService fundService)
    {
        _fundService = fundService;
    }

    // Event Fund Operations

    [HttpPost("event/{eventId}/create")]
    [Authorize(Roles = "Admin,EventManager")]
    public async Task<ApiResponse<EventFund>> CreateEventFund(Guid eventId, [FromBody] CreateEventFundRequest request)
    {
        return await _fundService.CreateEventFundAsync(eventId, request.EventManagerId, request.PlatformFeeRate);
    }

    [HttpGet("event/{eventId}")]
    [Authorize(Roles = "Admin,EventManager")]
    public async Task<ApiResponse<EventFund>> GetEventFund(Guid eventId)
    {
        return await _fundService.GetEventFundAsync(eventId);
    }

    [HttpPost("event/{eventId}/enable-withdrawal")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<bool>> EnableWithdrawal(Guid eventId)
    {
        return await _fundService.EnableWithdrawalAsync(eventId);
    }

    [HttpPost("event/{eventId}/disable-withdrawal")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<bool>> DisableWithdrawal(Guid eventId)
    {
        return await _fundService.DisableWithdrawalAsync(eventId);
    }

    // Fund Balance & Statistics

    [HttpGet("event/{eventId}/balance")]
    [Authorize(Roles = "Admin,EventManager")]
    public async Task<ApiResponse<decimal>> GetAvailableBalance(Guid eventId)
    {
        return await _fundService.GetAvailableBalanceAsync(eventId);
    }

    [HttpGet("event/{eventId}/revenue")]
    [Authorize(Roles = "Admin,EventManager")]
    public async Task<ApiResponse<decimal>> GetTotalRevenue(Guid eventId)
    {
        return await _fundService.GetTotalRevenueAsync(eventId);
    }

    [HttpGet("event/{eventId}/transactions")]
    [Authorize(Roles = "Admin,EventManager")]
    public async Task<ApiResponse<PaginatedResponseDto<FundTransaction>>> GetFundTransactions(
        Guid eventId,
        [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetFundTransactionsAsync(eventId, pagination);
    }

    // Withdrawal Operations

    [HttpPost("event/{eventId}/request-withdrawal")]
    [Authorize(Roles = "EventManager")]
    public async Task<ApiResponse<bool>> RequestWithdrawal(Guid eventId, [FromBody] WithdrawalRequest request)
    {
        var accountIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(accountIdClaim, out Guid accountId))
        {
            return ApiResponse<bool>.Fail("Invalid account ID");
        }

        return await _fundService.ProcessWithdrawalRequestAsync(eventId, request.Amount, accountId, request.Notes);
    }

    [HttpPost("withdrawal/{transactionId}/approve")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<bool>> ApproveWithdrawal(Guid transactionId, [FromBody] ApprovalRequest request)
    {
        var accountIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(accountIdClaim, out Guid accountId))
        {
            return ApiResponse<bool>.Fail("Invalid account ID");
        }

        return await _fundService.ApproveWithdrawalAsync(transactionId, accountId, request.Notes);
    }

    [HttpPost("withdrawal/{transactionId}/confirm-payment")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<bool>> ConfirmPayment(Guid transactionId, [FromBody] ConfirmPaymentRequest request)
    {
        var accountIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(accountIdClaim, out Guid accountId))
        {
            return ApiResponse<bool>.Fail("Invalid account ID");
        }

        return await _fundService.ConfirmPaymentAsync(transactionId, accountId, request.Notes);
    }

    [HttpPost("withdrawal/{transactionId}/reject")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<bool>> RejectWithdrawal(Guid transactionId, [FromBody] RejectionRequest request)
    {
        var accountIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(accountIdClaim, out Guid accountId))
        {
            return ApiResponse<bool>.Fail("Invalid account ID");
        }

        return await _fundService.RejectWithdrawalAsync(transactionId, accountId, request.Reason);
    }

    // Admin Operations

    [HttpGet("pending-withdrawals")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<FundTransaction>>> GetPendingWithdrawals(
        [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetPendingWithdrawalsAsync(pagination);
    }

    [HttpGet("pending-withdrawals-details")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetPendingWithdrawalsWithDetails(
        [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetPendingWithdrawalsWithDetailsAsync(pagination);
    }

    [HttpGet("processing-withdrawals-details")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetProcessingWithdrawalsWithDetails(
        [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetProcessingWithdrawalsWithDetailsAsync(pagination);
    }

    [HttpGet("all-withdrawal-requests-details")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetAllWithdrawalRequestsWithDetails(
        [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetAllWithdrawalRequestsWithDetailsAsync(pagination);
    }

    [HttpGet("all")]
    //[Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<EventFund>>> GetAllEventFunds(
        [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetAllEventFundsAsync(pagination);
    }

    [HttpPut("event/{eventId}/platform-fee")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<bool>> UpdatePlatformFeeRate(Guid eventId, [FromBody] UpdateFeeRateRequest request)
    {
        return await _fundService.UpdatePlatformFeeRateAsync(eventId, request.NewFeeRate);
    }

    [HttpPost("enable-withdrawal-for-completed-events")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<int>> EnableWithdrawalForCompletedEvents()
    {
        return await _fundService.EnableWithdrawalForCompletedEventsAsync();
    }

    [HttpGet("platform-statistics")]
    //[Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PlatformStatisticsDto>> GetPlatformStatistics()
    {
        return await _fundService.GetPlatformStatisticsAsync();
    }

    [HttpGet("successful-withdrawals-details")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetSuccessfulWithdrawalsWithDetails(
        [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetSuccessfulWithdrawalsWithDetailsAsync(pagination);
    }

    [HttpGet("withdrawals-by-user/{userId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetWithdrawalsByUserId(Guid userId, [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetWithdrawalsByUserIdAsync(userId, pagination);
    }

    [HttpGet("withdrawals-by-event/{eventId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetWithdrawalsByEventId(Guid eventId, [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetWithdrawalsByEventIdAsync(eventId, pagination);
    }

    [HttpGet("by-user/{userId}")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<EventFund>>> GetFundsByUserId(Guid userId, [FromQuery] PaginationRequestDto pagination)
    {
        return await _fundService.GetFundsByUserIdAsync(userId, pagination);
    }
}

// Request DTOs
public class CreateEventFundRequest
{
    public Guid EventManagerId { get; set; }
    public decimal PlatformFeeRate { get; set; } = 0.01m;
}

public class WithdrawalRequest
{
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
}

public class ApprovalRequest
{
    public string? Notes { get; set; }
}

public class ConfirmPaymentRequest
{
    public string? Notes { get; set; }
}

public class RejectionRequest
{
    [Required]
    [MinLength(1, ErrorMessage = "Rejection reason is required")]
    public string Reason { get; set; } = null!;
}

public class UpdateFeeRateRequest
{
    public decimal NewFeeRate { get; set; }
} 