using Data.Mongo.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using TicketService.Application.Common;
using TicketService.Application.Interfaces;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.DTOs.Requests;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
//[Authorize]
public class FundController : ControllerBase
{
private readonly IFundService _fundService;
private readonly IFundNotificationService _fundNotificationService;
private readonly IOrderService _orderService;

public FundController(IFundService fundService, IFundNotificationService fundNotificationService, IOrderService orderService)
{
    _fundService = fundService;
    _fundNotificationService = fundNotificationService;
    _orderService = orderService;
}

    // Event Fund Operations

    [HttpPost("event/{eventId}/create")]
    [Authorize(Roles = "Admin,EventManager")]
    public async Task<ApiResponse<EventFund>> CreateEventFund(Guid eventId, [FromBody] CreateEventFundRequest request)
    {
        var result = await _fundService.CreateEventFundAsync(eventId, request.EventManagerId, request.PlatformFeeRate);
        
        if (result.Success && result.Data != null)
        {
            await _fundNotificationService.NotifyFundCreated(eventId, result.Data);
        }
        
        return result;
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

        // Map accountId to userId
        var userIdResult = await _orderService.GetUserIdByAccountIdAsync(accountId);
        if (!userIdResult.Success || string.IsNullOrEmpty(userIdResult.Data))
        {
            return ApiResponse<bool>.Fail("User not found for account ID");
        }
        var userId = Guid.Parse(userIdResult.Data);

        var result = await _fundService.ProcessWithdrawalRequestAsync(eventId, request.Amount, accountId, request.Notes);

        if (result.Success)
        {
            var withdrawalDto = new WithdrawalRequestDto
            {
                Amount = request.Amount,
                Notes = request.Notes
            };
            await _fundNotificationService.NotifyWithdrawalRequested(eventId, userId, withdrawalDto);
        }

        return result;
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

        var userIdResult = await _orderService.GetUserIdByAccountIdAsync(accountId);
        if (!userIdResult.Success || string.IsNullOrEmpty(userIdResult.Data))
        {
            return ApiResponse<bool>.Fail("User not found for account ID");
        }
        var userId = Guid.Parse(userIdResult.Data);

        var result = await _fundService.ApproveWithdrawalAsync(transactionId, accountId, request.Notes);

        if (result.Success)
        {
            await _fundNotificationService.NotifyWithdrawalApproved(Guid.Empty, userId, transactionId);
        }

        return result;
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

        var userIdResult = await _orderService.GetUserIdByAccountIdAsync(accountId);
        if (!userIdResult.Success || string.IsNullOrEmpty(userIdResult.Data))
        {
            return ApiResponse<bool>.Fail("User not found for account ID");
        }
        var userId = Guid.Parse(userIdResult.Data);

        var result = await _fundService.ConfirmPaymentAsync(transactionId, accountId, request.Notes);

        if (result.Success)
        {
            await _fundNotificationService.NotifyPaymentConfirmed(Guid.Empty, userId, transactionId);
        }

        return result;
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

        var userIdResult = await _orderService.GetUserIdByAccountIdAsync(accountId);
        if (!userIdResult.Success || string.IsNullOrEmpty(userIdResult.Data))
        {
            return ApiResponse<bool>.Fail("User not found for account ID");
        }
        var userId = Guid.Parse(userIdResult.Data);

        var result = await _fundService.RejectWithdrawalAsync(transactionId, accountId, request.Reason);

        if (result.Success)
        {
            await _fundNotificationService.NotifyWithdrawalRejected(Guid.Empty, userId, transactionId, request.Reason);
        }

        return result;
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
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetPendingWithdrawalsWithDetails([FromQuery] WithdrawalFilterDto filter)
    {
        return await _fundService.GetPendingWithdrawalsWithDetailsAsync(filter);
    }

    [HttpGet("processing-withdrawals-details")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetProcessingWithdrawalsWithDetails([FromQuery] WithdrawalFilterDto filter)
    {
        return await _fundService.GetProcessingWithdrawalsWithDetailsAsync(filter);
    }

    [HttpGet("all-withdrawal-requests-details")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetAllWithdrawalRequestsWithDetails([FromQuery] WithdrawalFilterDto filter)
    {
        return await _fundService.GetAllWithdrawalRequestsWithDetailsAsync(filter);
    }

    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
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
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PlatformStatisticsDto>> GetPlatformStatistics()
    {
        return await _fundService.GetPlatformStatisticsAsync();
    }

    [HttpGet("successful-withdrawals-details")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetSuccessfulWithdrawalsWithDetails([FromQuery] WithdrawalFilterDto filter)
    {
        return await _fundService.GetSuccessfulWithdrawalsWithDetailsAsync(filter);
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

    [HttpGet("rejected-withdrawals-details")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<WithdrawalRequestDto>>> GetRejectWithdrawalsWithDetails([FromQuery] WithdrawalFilterDto filter)
    {
        return await _fundService.GetRejectWithdrawalsWithDetailsAsync(filter);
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