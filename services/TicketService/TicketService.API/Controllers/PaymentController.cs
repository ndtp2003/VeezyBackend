using Amazon.Runtime.Internal;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedPref.Enums;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using TicketService.Application.Common;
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

    public PaymentController(
        IPaymentService paymentService, 
        IOrderService orderService,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IVnPayService vnPayService,
        ITicketIssuedService ticketIssuedService)
    {
        _paymentService = paymentService;
        _orderService = orderService;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _vnPayService = vnPayService;
        _ticketIssuedService = ticketIssuedService;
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
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>> GetAll([FromQuery] PaginationRequestDto pagination)
    {
        return await _paymentService.GetAllPaymentAsync(pagination);
    }

    [HttpPost("test-VnPay-Sanbox")]
    public IActionResult CreatePaymentUrlVnpay(PaymentInformationModel model)
    {
        var url = _vnPayService.CreatePaymentUrlAsync(model, HttpContext);

        return Ok(new { paymentUrl = url });
    }

    [HttpPost("VnPay")]
    public IActionResult CreatePaymentVnpay(string orderId)
    {
        var url = _vnPayService.CreatePaymentVnPayAsync(orderId, HttpContext);

        return Ok(new { paymentUrl = url });
    }

    [HttpGet("PaymentCallbackVnpay")]
    public async Task<ApiResponse<PaymentFinalResponse>> PaymentCallbackVnpay()
    {
        var response = _vnPayService.ExecutePaymentAsync(Request.Query);
        if(response is null)
        {
            return ApiResponse<PaymentFinalResponse>.Fail("Invalid payment response");
        }

        var parts = response.OrderDescription.Split(' ');

        string orderCode = parts.Length >= 2 ? parts[1] : null;
        double amount = parts.Length == 3 ? double.Parse(parts[2]) : 0;

        // Update order status
        var updateOrderStatus = await _orderService.UpdateStatusAsync(orderCode, "Paid");
        if (!updateOrderStatus.Success)
        {
            return ApiResponse<PaymentFinalResponse>.Fail("Failed to update order status");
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
            return ApiResponse<PaymentFinalResponse>.Fail("Failed to create payment record");
        }

        // Generate tickets for the order
        var generateTickets = await _ticketIssuedService.GenerateTicketsAsync(orderCode);
        if (!generateTickets.Success)
        {
            return ApiResponse<PaymentFinalResponse>.Fail($"Payment successful but failed to generate tickets: {generateTickets.Message}");
        }

        return createPayment;
    }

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
        var verifyResult = await _paymentService.VerifyPaymentAsync(orderId);
        if (verifyResult.Success && verifyResult.Data)
        {
            // Update order status to Paid if payment is verified
            await _orderService.UpdateStatusAsync(orderId, "Paid");
        }
        return verifyResult;
    }
}

/*public class TestPaymentRequest
{
    public decimal Amount { get; set; }
} */