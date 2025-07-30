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
        IHubContext<NotificationHub> hubContext) // Thêm hubContext
    {
        _paymentService = paymentService;
        _orderService = orderService;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _vnPayService = vnPayService;
        _ticketIssuedService = ticketIssuedService;
        _fundService = fundService;
        _rollbackService = rollbackService; // ✅ NEW: Assign rollback service
        _hubContext = hubContext;
    }

    /*    [HttpPost("test-qr")]
        [AllowAnonymous]
        public async Task<ApiResponse<PaymentResponse>> TestCreateQR([FromBody] TestPaymentRequest testRequest)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("VietQR");
                client.DefaultRequestHeaders.Add("x-client-id", _configuration["VietQR:ClientId"]);
                client.DefaultRequestHeaders.Add("x-api-key", _configuration["VietQR:ApiKey"]);

                var qrRequest = new
                {
                    accountNo = _configuration["VietQR:AccountNo"],
                    accountName = _configuration["VietQR:AccountName"],
                    acqId = int.Parse(_configuration["VietQR:BankBin"]),
                    amount = (int)testRequest.Amount,
                    addInfo = "Test payment",
                    format = "text",
                    template = "compact"
                };

                var response = await client.PostAsJsonAsync("https://api.vietqr.io/v2/generate", qrRequest);
                response.EnsureSuccessStatusCode();

                var content = await response.Content.ReadFromJsonAsync<JsonElement>();
                var data = content.GetProperty("data");

                var paymentResponse = new PaymentResponse
                {
                    OrderId = Guid.NewGuid().ToString(),
                    QrCode = data.GetProperty("qrCode").GetString()!,
                    QrDataUrl = data.GetProperty("qrDataURL").GetString()!,
                    Amount = testRequest.Amount,
                    AccountNo = _configuration["VietQR:AccountNo"]!,
                    AccountName = _configuration["VietQR:AccountName"]!,
                    BankName = _configuration["VietQR:BankName"]!,
                    AddInfo = "Test payment",
                    ExpiredAt = DateTime.UtcNow.AddMinutes(30)
                };

                return ApiResponse<PaymentResponse>.Succeed(paymentResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaymentResponse>.Fail(ex.Message);
            }
        }*/

    /*[HttpPost("test-qr2")]
    [AllowAnonymous]
    public IActionResult GenerateQr([FromForm] string acc, string bank, long amount, string des)
    {
        if (string.IsNullOrEmpty(acc) ||
            string.IsNullOrEmpty(bank) ||
            amount <= 0 ||
            string.IsNullOrEmpty(des))
        {
            return BadRequest("Invalid input");
        }

        // T?o URL QR
        var url = $"https://qr.sepay.vn/img?acc={acc}&bank={bank}&amount={amount}&des={Uri.EscapeDataString(des)}";

        return Ok(new { qrUrl = url });
    }*/

    [HttpGet]
    //[Authorize(Roles = "Admin")]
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
            // Create filter DTO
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
            
            // Send SignalR notification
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
        // Get order details first
        var orderResult = await _orderService.GetByIdAsync(orderId);
        if (!orderResult.Success)
        {
            return BadRequest(new { error = "Order not found" });
        }

        var order = orderResult.Data;

        // If order total is 0 (free tickets), process directly without VNPay
        if (order.TotalAmount <= 0)
        {
            return await ProcessFreeOrder(orderId);
        }

        // Normal payment flow for paid tickets - ✅ EXTENDED HOLDUNTIL SOLUTION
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
            // Get order details
            var orderResult = await _orderService.GetByIdAsync(orderId);
            if (!orderResult.Success)
            {
                return BadRequest(new { error = "Order not found" });
            }

            var order = orderResult.Data;

            // Verify order is actually free
            if (order.TotalAmount > 0)
            {
                return BadRequest(new { error = "This order requires payment. Please use VNPay." });
            }

            // Update order status to Paid (even though it's free)
            var updateOrderStatus = await _orderService.UpdateStatusAsync(orderId, "Paid");
            if (!updateOrderStatus.Success)
            {
                return BadRequest(new { error = "Failed to update order status" });
            }

            // Create payment record for tracking (amount = 0)
            var payment = new PaymentFinalResponse
            {
                OrderId = orderId,
                Amount = "0",
                PaymentMethod = PaymentMethod.Free, // You may need to add this enum value
                PaymentStatus = PaymentStatus.Success,
                TransactionCode = $"FREE_{DateTime.UtcNow.Ticks}",
                PaidAt = DateTime.UtcNow,
            };

            // Skip creating payment record for free orders or create with amount 0
            // var createPayment = await _paymentService.CreatePaymentVnPayAsync(payment);

            // ✅ NEW: Add customer to event attendance for notification feature  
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

            // ✅ NEW: Update sold tickets count for event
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

            // Generate tickets directly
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

        // Check if payment was successful
        if (response.Success != true || response.PaymentId == "0")
        {
            // ✅ ENHANCED: Payment failed - use rollback service to restore inventory and discount
            if (!string.IsNullOrEmpty(orderCode))
            {
                // Use rollback service to handle failed payment comprehensively
                var rollbackReason = $"VNPay payment failed. VnPayResponseCode: {response.VnPayResponseCode}, TransactionId: {response.TransactionId}";
                var rollbackSuccess = await _rollbackService.RollbackFailedPaymentAsync(orderCode, rollbackReason);

                // Create failed payment record for tracking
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

                // Log rollback result
                if (!rollbackSuccess)
                {
                    Console.WriteLine($"WARNING: Rollback failed for order {orderCode}. Manual intervention may be required.");
                }
            }

            return Content(CreateSimpleCallbackHtml("error", $"Payment failed: {response.OrderDescription}"), "text/html");
        }

        // Get order details for fund transaction
        var orderResult = await _orderService.GetByIdAsync(orderCode);
        if (!orderResult.Success)
        {
            return Content(CreateSimpleCallbackHtml("error", "Order not found"), "text/html");
        }

        // Update order status
        var updateOrderStatus = await _orderService.UpdateStatusAsync(orderCode, "Paid");
        if (!updateOrderStatus.Success)
        {
            return Content(CreateSimpleCallbackHtml("error", "Failed to update order status"), "text/html");
        }

        // Create payment record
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

        // Add revenue to event fund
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

        // Add customer to event attendance for notification feature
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

        // ✅ NEW: Update sold tickets count for event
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

        // Generate tickets for the order
        var generateTickets = await _ticketIssuedService.GenerateTicketsAsync(orderCode);
        if (!generateTickets.Success)
        {
            // ✅ CRITICAL: Payment successful but ticket generation failed
            // This requires special handling as user has already paid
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

            return Content(CreateSimpleCallbackHtml("error", $"Payment successful but failed to generate tickets: {generateTickets.Message}. Support team has been notified."), "text/html");
        }

        // SUCCESS - Send success message to parent window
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

        return $@"
<!DOCTYPE html>
<html>
<head><title>Processing...</title></head>
<body>
    <script>
        if (window.opener) {{
            window.opener.postMessage({{
                type: '{messageType}',
                message: '{message}',{messageData}
            }}, '*');
        }}
        window.close();
    </script>
</body>
</html>";
    }

    //[HttpGet("PaymentCallbackVnpay2")]
    //public async Task<ApiResponse<PaymentFinalResponse>> PaymentCallbackVnpay2()
    //{
    //    var response = _vnPayService.ExecutePaymentAsync(Request.Query);
    //    if(response is null)
    //    {
    //        return ApiResponse<PaymentFinalResponse>.Fail("Invalid payment response");
    //    }

    //    var parts = response.OrderDescription.Split(' ');
    //    string orderCode = parts.Length >= 2 ? parts[1] : null;
    //    double amount = parts.Length == 3 ? double.Parse(parts[2]) : 0;

    //    // Check if payment was successful
    //    if (response.Success != true || response.PaymentId == "0")
    //    {
    //        // ✅ ENHANCED: Payment failed - use rollback service to restore inventory and discount
    //        if (!string.IsNullOrEmpty(orderCode))
    //        {
    //            // Use rollback service to handle failed payment comprehensively
    //            var rollbackReason = $"VNPay payment failed. VnPayResponseCode: {response.VnPayResponseCode}, TransactionId: {response.TransactionId}";
    //            var rollbackSuccess = await _rollbackService.RollbackFailedPaymentAsync(orderCode, rollbackReason);
                
    //            // Create failed payment record for tracking
    //            var failedPayment = new PaymentFinalResponse
    //            {
    //                OrderId = orderCode,
    //                Amount = amount.ToString(),
    //                PaymentMethod = PaymentMethod.VnPay,
    //                PaymentStatus = PaymentStatus.Failed,
    //                TransactionCode = response.TransactionId,
    //                PaidAt = DateTime.UtcNow,
    //            };
                
    //            await _paymentService.CreatePaymentVnPayAsync(failedPayment);

    //            // Log rollback result
    //            if (!rollbackSuccess)
    //            {
    //                Console.WriteLine($"WARNING: Rollback failed for order {orderCode}. Manual intervention may be required.");
    //            }
    //        }
            
    //        return ApiResponse<PaymentFinalResponse>.Fail($"Payment failed: {response.OrderDescription}");
    //    }

    //    // Get order details for fund transaction
    //    var orderResult = await _orderService.GetByIdAsync(orderCode);
    //    if (!orderResult.Success)
    //    {
    //        return ApiResponse<PaymentFinalResponse>.Fail("Order not found");
    //    }

    //    // Update order status
    //    var updateOrderStatus = await _orderService.UpdateStatusAsync(orderCode, "Paid");
    //    if (!updateOrderStatus.Success)
    //    {
    //        return ApiResponse<PaymentFinalResponse>.Fail("Failed to update order status");
    //    }

    //    // Create payment record
    //    var payment = new PaymentFinalResponse
    //    {
    //        OrderId = orderCode,
    //        Amount = amount.ToString(),
    //        PaymentMethod = PaymentMethod.VnPay,
    //        PaymentStatus = PaymentStatus.Success,
    //        TransactionCode = response.TransactionId,
    //        PaidAt = DateTime.UtcNow,
    //    };
    //    var createPayment = await _paymentService.CreatePaymentVnPayAsync(payment);
    //    if (!createPayment.Success)
    //    {
    //        return ApiResponse<PaymentFinalResponse>.Fail("Failed to create payment record");
    //    }

    //    // Add revenue to event fund
    //    if (Guid.TryParse(orderResult.Data.EventId, out Guid eventId) && 
    //        Guid.TryParse(orderResult.Data.CustomerId, out Guid customerId))
    //    {
    //        var addRevenueResult = await _fundService.AddRevenueAsync(
    //            eventId, 
    //            orderCode, 
    //            (decimal)amount, 
    //            customerId, 
    //            $"Ticket purchase payment - Order: {orderCode}"
    //        );

    //        if (!addRevenueResult.Success)
    //        {
    //            // Log warning but don't fail the payment process
    //            // TODO: Add logging here
    //            Console.WriteLine($"Warning: Failed to add revenue to event fund: {addRevenueResult.Message}");
    //        }
    //    }

    //    // ✅ NEW: Add customer to event attendance for notification feature
    //    try
    //    {
    //        if (!string.IsNullOrEmpty(orderResult.Data.EventId) && !string.IsNullOrEmpty(orderResult.Data.CustomerId))
    //        {
    //            var attendanceResult = await _paymentService.CreateCustomerAttendanceAsync(
    //                orderResult.Data.EventId, 
    //                orderResult.Data.CustomerId
    //            );
                
    //            if (!attendanceResult)
    //            {
    //                Console.WriteLine("Warning: Failed to create customer attendance record");
    //            }
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        Console.WriteLine($"Warning: Failed to add customer attendance: {ex.Message}");
    //    }

    //    // ✅ NEW: Update sold tickets count for event
    //    try
    //    {
    //        var updateSoldTicketsResult = await _paymentService.UpdateSoldTicketsCountAfterPaymentAsync(orderCode);
    //        if (!updateSoldTicketsResult)
    //        {
    //            Console.WriteLine("Warning: Failed to update sold tickets count for event");
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        Console.WriteLine($"Warning: Failed to update sold tickets count: {ex.Message}");
    //    }

    //    // Generate tickets for the order
    //    var generateTickets = await _ticketIssuedService.GenerateTicketsAsync(orderCode);
    //    if (!generateTickets.Success)
    //    {
    //        // ✅ CRITICAL: Payment successful but ticket generation failed
    //        // This requires special handling as user has already paid
    //        var rollbackReason = $"Ticket generation failed after successful payment. Error: {generateTickets.Message}";
    //        var rollbackSuccess = await _rollbackService.RollbackTicketGenerationFailureAsync(
    //            orderCode, 
    //            payment.TransactionCode, 
    //            rollbackReason
    //        );

    //        if (!rollbackSuccess)
    //        {
    //            Console.WriteLine($"CRITICAL ERROR: Failed to handle ticket generation failure rollback for order {orderCode}");
    //        }

    //        return ApiResponse<PaymentFinalResponse>.Fail($"Payment successful but failed to generate tickets: {generateTickets.Message}. Support team has been notified.");
    //    }

    //    return createPayment;
    //}

    /*    [HttpGet("PaymentCallbackVnpay")]
        public PaymentResponseModel PaymentCallbackVnpay()
        {
            var response = _vnPayService.ExecutePaymentAsync(Request.Query);
            return response;
        }*/


/*    [HttpPost("create/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<PaymentResponse>> CreatePayment(string orderId)
    {
        return await _paymentService.CreatePaymentAsync(orderId);
    }*/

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