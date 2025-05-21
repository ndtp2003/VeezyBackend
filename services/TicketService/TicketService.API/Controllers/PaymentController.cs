using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Application.Common;
using System.Net.Http.Json;
using System.Text.Json;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly IOrderService _orderService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public PaymentController(
        IPaymentService paymentService, 
        IOrderService orderService,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _paymentService = paymentService;
        _orderService = orderService;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    [HttpPost("test-qr")]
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
    }

    [HttpPost("create/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<PaymentResponse>> CreatePayment(string orderId)
    {
        return await _paymentService.CreatePaymentAsync(orderId);
    }

    [HttpGet("status/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<PaymentResponse>> GetPaymentStatus(string orderId)
    {
        return await _paymentService.GetPaymentStatusAsync(orderId);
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

public class TestPaymentRequest
{
    public decimal Amount { get; set; }
} 