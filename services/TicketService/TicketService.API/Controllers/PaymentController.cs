using Amazon.Runtime.Internal;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Enums;
using SharedPref.Hubs;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Domain.Models;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly IOrderService _orderService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly IVnPayService _vnPayService;
    private readonly ITicketIssuedService _ticketIssuedService;
    private readonly IFundService _fundService;
    private readonly IPaymentRollbackService _rollbackService; // ✅ NEW: Rollback service
    private readonly IHubContext<NotificationHub> _hubContext;

    public PaymentController(
        IPaymentService paymentService, 
        IOrderService orderService,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IVnPayService vnPayService,
        ITicketIssuedService ticketIssuedService,
        IFundService fundService,
        IPaymentRollbackService rollbackService,
        IHubContext<NotificationHub> hubContext)
    {
        _paymentService = paymentService;
        _orderService = orderService;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _vnPayService = vnPayService;
        _ticketIssuedService = ticketIssuedService;
        _fundService = fundService;
        _rollbackService = rollbackService;
        _hubContext = hubContext;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>> GetAll(
        [FromQuery] string? searchTerm,
        [FromQuery] string? orderId,
        [FromQuery] PaymentMethod? paymentMethod,
        [FromQuery] PaymentStatus? paymentStatus,
        [FromQuery] decimal? minAmount,
        [FromQuery] decimal? maxAmount,
        [FromQuery] string? transactionCode,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = true)
    {
        try
        {
            var filter = new PaymentFilterDto
            {
                SearchTerm = searchTerm,
                OrderId = orderId,
                PaymentMethod = paymentMethod,
                PaymentStatus = paymentStatus,
                MinAmount = minAmount,
                MaxAmount = maxAmount,
                TransactionCode = transactionCode,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _paymentService.GetPaymentsWithFilterAsync(filter);
            
            await _hubContext.Clients.All.SendAsync("OnPaymentListFetched", new { 
                totalItems = result.Data?.TotalItems ?? 0,
                currentPage = result.Data?.PageNumber ?? 1
            });
            
            return result;
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>.Fail($"An error occurred while retrieving filtered payments: {ex.Message}");
        }
    }

    [HttpPost("test-VnPay-Sanbox")]
    public IActionResult CreatePaymentUrlVnpay(PaymentInformationModel model)
    {
        var url = _vnPayService.CreatePaymentUrlAsync(model, HttpContext);

        return Ok(new { paymentUrl = url });
    }

    [HttpPost("VnPay")]
    public async Task<IActionResult> CreatePaymentVnpay(string orderId)
    {
        var orderResult = await _orderService.GetByIdAsync(orderId);
        if (!orderResult.Success)
        {
            return BadRequest(new { error = "Order not found" });
        }

        var order = orderResult.Data;

        if (order.TotalAmount <= 0)
        {
            return await ProcessFreeOrder(orderId);
        }

        var url = await _vnPayService.CreatePaymentVnPayAsync(orderId, HttpContext);
        await _hubContext.Clients.All.SendAsync("OnPaymentCreated", new { orderId, paymentUrl = url });
        return Ok(new { paymentUrl = url });
    }

    [HttpPost("process-free-order/{orderId}")]
    [Authorize]
    public async Task<IActionResult> ProcessFreeOrder(string orderId)
    {
        try
        {
            var orderResult = await _orderService.GetByIdAsync(orderId);
            if (!orderResult.Success)
            {
                return BadRequest(new { error = "Order not found" });
            }

            var order = orderResult.Data;

            if (order.TotalAmount > 0)
            {
                return BadRequest(new { error = "This order requires payment. Please use VNPay." });
            }

            var updateOrderStatus = await _orderService.UpdateStatusAsync(orderId, "Paid");
            if (!updateOrderStatus.Success)
            {
                return BadRequest(new { error = "Failed to update order status" });
            }

            var payment = new PaymentFinalResponse
            {
                OrderId = orderId,
                Amount = "0",
                PaymentMethod = PaymentMethod.Free,
                PaymentStatus = PaymentStatus.Success,
                TransactionCode = $"FREE_{DateTime.UtcNow.Ticks}",
                PaidAt = DateTime.UtcNow,
            };
 
            try
            {
                if (!string.IsNullOrEmpty(order.EventId) && !string.IsNullOrEmpty(order.CustomerId))
                {
                    var attendanceResult = await _paymentService.CreateCustomerAttendanceAsync(
                        order.EventId, 
                        order.CustomerId
                    );
                    
                    if (!attendanceResult)
                    {
                        Console.WriteLine("Warning: Failed to create customer attendance record");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Failed to add customer attendance: {ex.Message}");
            }

            try
            {
                var updateSoldTicketsResult = await _paymentService.UpdateSoldTicketsCountAfterPaymentAsync(orderId);
                if (!updateSoldTicketsResult)
                {
                    Console.WriteLine("Warning: Failed to update sold tickets count for event");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Failed to update sold tickets count: {ex.Message}");
            }

            var generateTickets = await _ticketIssuedService.GenerateTicketsAsync(orderId);
            if (!generateTickets.Success)
            {
                return BadRequest(new { error = $"Failed to generate tickets: {generateTickets.Message}" });
            }

            await _hubContext.Clients.All.SendAsync("OnOrderPaidFree", orderId);

            return Ok(new { 
                success = true, 
                message = "Free tickets processed successfully",
                orderId = orderId,
                tickets = generateTickets.Data 
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"An error occurred: {ex.Message}" });
        }
    }

    [HttpGet("PaymentCallbackVnpay")]
    public async Task<IActionResult> PaymentCallbackVnpay()
    {
        var response = _vnPayService.ExecutePaymentAsync(Request.Query);
        if (response is null)
        {
            return Content(CreateSimpleCallbackHtml("error", "Invalid payment response"), "text/html");
        }

        var parts = response.OrderDescription.Split(' ');
        string orderCode = parts.Length >= 2 ? parts[1] : null;
        double amount = parts.Length == 3 ? double.Parse(parts[2]) : 0;

        if (response.Success != true || response.PaymentId == "0")
        {
            if (!string.IsNullOrEmpty(orderCode))
            {
                var rollbackReason = $"VNPay payment failed. VnPayResponseCode: {response.VnPayResponseCode}, TransactionId: {response.TransactionId}";
                var rollbackSuccess = await _rollbackService.RollbackFailedPaymentAsync(orderCode, rollbackReason);

                var failedPayment = new PaymentFinalResponse
                {
                    OrderId = orderCode,
                    Amount = amount.ToString(),
                    PaymentMethod = PaymentMethod.VnPay,
                    PaymentStatus = PaymentStatus.Failed,
                    TransactionCode = response.TransactionId,
                    PaidAt = DateTime.UtcNow,
                };

                await _paymentService.CreatePaymentVnPayAsync(failedPayment);

                if (!rollbackSuccess)
                {
                    Console.WriteLine($"WARNING: Rollback failed for order {orderCode}. Manual intervention may be required.");
                }
            }

            return Content(CreateSimpleCallbackHtml("error", $"Payment failed: {response.OrderDescription}"), "text/html");
        }

        var orderResult = await _orderService.GetByIdAsync(orderCode);
        if (!orderResult.Success)
        {
            return Content(CreateSimpleCallbackHtml("error", "Order not found"), "text/html");
        }

        var updateOrderStatus = await _orderService.UpdateStatusAsync(orderCode, "Paid");
        if (!updateOrderStatus.Success)
        {
            return Content(CreateSimpleCallbackHtml("error", "Failed to update order status"), "text/html");
        }

        var payment = new PaymentFinalResponse
        {
            OrderId = orderCode,
            Amount = amount.ToString(),
            PaymentMethod = PaymentMethod.VnPay,
            PaymentStatus = PaymentStatus.Success,
            TransactionCode = response.TransactionId,
            PaidAt = DateTime.UtcNow,
        };
        var createPayment = await _paymentService.CreatePaymentVnPayAsync(payment);
        if (!createPayment.Success)
        {
            return Content(CreateSimpleCallbackHtml("error", "Failed to create payment record"), "text/html");
        }

        if (Guid.TryParse(orderResult.Data.EventId, out Guid eventId) &&
            Guid.TryParse(orderResult.Data.CustomerId, out Guid customerId))
        {
            var addRevenueResult = await _fundService.AddRevenueAsync(
                eventId,
                orderCode,
                (decimal)amount,
                customerId,
                $"Ticket purchase payment - Order: {orderCode}"
            );

            if (!addRevenueResult.Success)
            {
                Console.WriteLine($"Warning: Failed to add revenue to event fund: {addRevenueResult.Message}");
            }
        }

        try
        {
            if (!string.IsNullOrEmpty(orderResult.Data.EventId) && !string.IsNullOrEmpty(orderResult.Data.CustomerId))
            {
                var attendanceResult = await _paymentService.CreateCustomerAttendanceAsync(
                    orderResult.Data.EventId,
                    orderResult.Data.CustomerId
                );

                if (!attendanceResult)
                {
                    Console.WriteLine("Warning: Failed to create customer attendance record");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to add customer attendance: {ex.Message}");
        }

        try
        {
            var updateSoldTicketsResult = await _paymentService.UpdateSoldTicketsCountAfterPaymentAsync(orderCode);
            if (!updateSoldTicketsResult)
            {
                Console.WriteLine("Warning: Failed to update sold tickets count for event");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to update sold tickets count: {ex.Message}");
        }

        var generateTickets = await _ticketIssuedService.GenerateTicketsAsync(orderCode);
        if (!generateTickets.Success)
        {
            var rollbackReason = $"Ticket generation failed after successful payment. Error: {generateTickets.Message}";
            var rollbackSuccess = await _rollbackService.RollbackTicketGenerationFailureAsync(
                orderCode, 
                payment.TransactionCode, 
                rollbackReason
            );

            if (!rollbackSuccess)
            {
                Console.WriteLine($"CRITICAL ERROR: Failed to handle ticket generation failure rollback for order {orderCode}");
            }
            var notificationFail = await _paymentService.CreateNotificationAsync(
                orderResult.Data.CustomerId,
                1,
                orderCode
            );
            await _hubContext.Clients.User(orderResult.Data.CustomerId)
                .SendAsync("ReceiveNotification", notificationFail);
            return Content(CreateSimpleCallbackHtml("error", $"Payment successful but failed to generate tickets: {generateTickets.Message}. Please contact with Event Manager of this event or with Admin."), "text/html");
        }
        var notification = await _paymentService.CreateNotificationAsync(
            orderResult.Data.CustomerId,
            0,
            orderCode
        );
        await _hubContext.Clients.User(orderResult.Data.CustomerId)
            .SendAsync("ReceiveNotification", notification);
        return Content(CreateSimpleCallbackHtml("success", "Payment successful", orderCode, amount.ToString(), response.TransactionId), "text/html");
    }

    private string CreateSimpleCallbackHtml(string status, string message, string orderId = null, string amount = null, string transactionCode = null)
    {
        var messageType = status == "success" ? "PAYMENT_SUCCESS" : "PAYMENT_ERROR";
        var messageData = "";

        if (status == "success")
        {
            messageData = $@"
                orderId: '{orderId}',
                amount: '{amount}',
                transactionCode: '{transactionCode}',";
        }

        // Build frontend URL for fallback navigation
        var frontendBaseUrl = _configuration["Frontend:BaseUrl"] ?? _configuration["FRONTEND_BASE_URL"] ?? "http://localhost:5173";
        if (frontendBaseUrl.EndsWith("/")) frontendBaseUrl = frontendBaseUrl.TrimEnd('/');
        var successUrl = $"{frontendBaseUrl}/payment-success";
        var failedUrl = $"{frontendBaseUrl}/payment-failed";

        return $@"
<!DOCTYPE html>
<html>
<head><title>Processing...</title></head>
<body>
    <script>
        try {{
            if (window.opener) {{
                window.opener.postMessage({{
                    type: '{messageType}',
                    message: '{message}',{messageData}
                }}, '*');
                setTimeout(function() {{ window.close(); }}, 150);
            }} else {{
                // Fallback: navigate this window to frontend page
                window.location.href = '{(status == "success" ? "" : "").Replace("", "")}' || '{(status == "success" ? successUrl : failedUrl)}';
            }}
        }} catch (e) {{
            window.location.href = '{(status == "success" ? successUrl : failedUrl)}';
        }}
    </script>
</body>
</html>";
    }

    [HttpGet("order/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<PaymentFinalResponse>> GetPaymentByOrderId(string orderId)
    {
        return await _paymentService.GetPaymentByOrderIdAsync(orderId);
    }

    [HttpGet("payment/{paymentId}")]
    [Authorize]
    public async Task<ApiResponse<PaymentFinalResponse>> GetPaymentByPaymentId(string paymentId)
    {
        return await _paymentService.GetPaymentByPaymentIdAsync(paymentId);
    }

    [HttpPost("verify/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<bool>> VerifyPayment(string orderId)
    {
        var result = await _paymentService.VerifyPaymentAsync(orderId);
        if (result.Success)
        {
            await _hubContext.Clients.All.SendAsync("OnPaymentVerified", orderId);
        }
        return result;
    }
}

/*public class TestPaymentRequest
{
    public decimal Amount { get; set; }
} */