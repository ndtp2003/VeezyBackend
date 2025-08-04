using AutoMapper;
using Data.Mongo;
using Data.Mongo.Entities;
using Microsoft.Extensions.Configuration;
using MongoDB.Driver;
using SharedPref.Enums;
using System.Net.Http.Json;
using System.Text.Json;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Domain.Interfaces;
using TicketService.Domain.Models;

namespace TicketService.Infrastructure.Services;

public class PaymentService : IPaymentService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly string _clientId;
    private readonly string _apiKey;
    private readonly string _accountNo;
    private readonly string _accountName;
    private readonly string _bankBin;
    private readonly IMapper _mapper;
    private readonly MongoDbContext _mongoContext;

    public PaymentService(
        IOrderRepository orderRepository,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IMapper mapper,
        MongoDbContext mongoContext)
    {
        _orderRepository = orderRepository;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _mapper = mapper;
        _mongoContext = mongoContext;

        // Get VietQR configuration
        _clientId = _configuration["VietQR:ClientId"] ?? throw new ArgumentNullException("VietQR:ClientId");
        _apiKey = _configuration["VietQR:ApiKey"] ?? throw new ArgumentNullException("VietQR:ApiKey");
        _accountNo = _configuration["VietQR:AccountNo"] ?? throw new ArgumentNullException("VietQR:AccountNo");
        _accountName = _configuration["VietQR:AccountName"] ?? throw new ArgumentNullException("VietQR:AccountName");
        _bankBin = _configuration["VietQR:BankBin"] ?? throw new ArgumentNullException("VietQR:BankBin");
    }

    public async Task<ApiResponse<PaymentResponse>> CreatePaymentAsync(string orderId)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
                return ApiResponse<PaymentResponse>.Fail("Order not found");

            if (order.OrderStatus != SharedPref.Enums.TicketOrderStatus.Pending)
                return ApiResponse<PaymentResponse>.Fail("Order is not in pending status");

            var client = _httpClientFactory.CreateClient("VietQR");
            client.DefaultRequestHeaders.Add("x-client-id", _clientId);
            client.DefaultRequestHeaders.Add("x-api-key", _apiKey);

            var request = new
            {
                accountNo = _accountNo,
                accountName = _accountName,
                acqId = int.Parse(_bankBin),
                amount = (int)order.TotalAmount,
                addInfo = $"Thanh toan don hang {orderId}",
                format = "text",
                template = "compact"
            };

            var response = await client.PostAsJsonAsync("https://api.vietqr.io/v2/generate", request);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadFromJsonAsync<JsonElement>();
            var data = content.GetProperty("data");

            var paymentResponse = new PaymentResponse
            {
                OrderId = orderId,
                QrCode = data.GetProperty("qrCode").GetString()!,
                QrDataUrl = data.GetProperty("qrDataURL").GetString()!,
                Amount = order.TotalAmount,
                AccountNo = _accountNo,
                AccountName = _accountName,
                BankName = _configuration["VietQR:BankName"]!,
                AddInfo = request.addInfo,
                ExpiredAt = order.HoldUntil
            };

            return ApiResponse<PaymentResponse>.Succeed(paymentResponse);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaymentResponse>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaymentResponse>> GetPaymentStatusAsync(string orderId)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
                return ApiResponse<PaymentResponse>.Fail("Order not found");

            // In a real implementation, you would call VietQR API to check payment status
            // For now, we'll just return the order status
            var paymentResponse = new PaymentResponse
            {
                OrderId = orderId,
                Amount = order.TotalAmount,
                AccountNo = _accountNo,
                AccountName = _accountName,
                BankName = _configuration["VietQR:BankName"]!,
                AddInfo = $"Thanh toan don hang {orderId}",
                ExpiredAt = order.HoldUntil
            };

            return ApiResponse<PaymentResponse>.Succeed(paymentResponse);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaymentResponse>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<bool>> VerifyPaymentAsync(string orderId)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
                return ApiResponse<bool>.Fail("Order not found");

            // In a real implementation, you would verify the payment with VietQR API
            // For now, we'll just return true if the order is paid
            return ApiResponse<bool>.Succeed(order.OrderStatus == SharedPref.Enums.TicketOrderStatus.Paid);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaymentFinalResponse>> CreatePaymentVnPayAsync(PaymentFinalResponse paymentDto)
    {
        try
        {
            var order = await _orderRepository.GetByIdAsync(paymentDto.OrderId);
            if (order == null)
                return ApiResponse<PaymentFinalResponse>.Fail("Order not found");

            if (order.OrderStatus != SharedPref.Enums.TicketOrderStatus.Paid)
                return ApiResponse<PaymentFinalResponse>.Fail("Order is not success");

            var payment = new Payment
            {
                PaymentId = new Guid(),
                OrderId = paymentDto.OrderId,
                Amount = decimal.Parse(paymentDto.Amount.ToString()),
                PaymentMethod = PaymentMethod.VnPay,
                PaymentStatus = PaymentStatus.Success,
                TransactionCode = paymentDto.TransactionCode,
                PaidAt = paymentDto.PaidAt
            };

            var createdPayment = await _orderRepository.CreatePaymentVnPayAsync(payment);

            if (createdPayment == null)
                return ApiResponse<PaymentFinalResponse>.Fail("Failed to create payment");

            var response = new PaymentFinalResponse
            {
                PaymentId = createdPayment.PaymentId,
                OrderId = paymentDto.OrderId,
                Amount = createdPayment.Amount.ToString(),
                PaymentMethod = createdPayment.PaymentMethod,
                PaymentStatus = createdPayment.PaymentStatus,
                TransactionCode = createdPayment.TransactionCode,
                PaidAt = createdPayment.PaidAt
            };

            return ApiResponse<PaymentFinalResponse>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaymentFinalResponse>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaymentFinalResponse>> GetPaymentByOrderIdAsync(string orderId)
    {
        try
        {
            var payment = await _orderRepository.GetPaymentByOrderIdAsync(orderId);
            if (payment == null)
                return ApiResponse<PaymentFinalResponse>.Fail("Payment not found");

            var response = _mapper.Map<PaymentFinalResponse>(payment);
            return ApiResponse<PaymentFinalResponse>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaymentFinalResponse>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaymentFinalResponse>> GetPaymentByPaymentIdAsync(string paymentId)
    {
        try
        {
            var payment = await _orderRepository.GetPaymentByPaymentIdAsync(paymentId);
            if (payment == null)
                return ApiResponse<PaymentFinalResponse>.Fail("Payment not found");

            var response = _mapper.Map<PaymentFinalResponse>(payment);
            return ApiResponse<PaymentFinalResponse>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaymentFinalResponse>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>> GetAllPaymentAsync(PaginationRequestDto request)
    {
        try
        {
            var payments = await _orderRepository.GetAllPaymentAsync(request.PageNumber, request.PageSize);
            var totalItems = await _orderRepository.GetTotalPaymentCountAsync();

            var response = new PaginatedResponseDto<PaymentFinalResponse>(
                _mapper.Map<List<PaymentFinalResponse>>(payments),
                request.PageNumber,
                request.PageSize,
                int.Parse(totalItems.ToString())
            );

            return ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>.Fail(ex.Message);
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>> GetPaymentsWithFilterAsync(PaymentFilterDto filter)
    {
        try
        {
            // Map DTO to Domain model
            var filterModel = new PaymentFilterModel
            {
                SearchTerm = filter.SearchTerm,
                OrderId = filter.OrderId,
                PaymentMethod = filter.PaymentMethod,
                PaymentStatus = filter.PaymentStatus,
                MinAmount = filter.MinAmount,
                MaxAmount = filter.MaxAmount,
                TransactionCode = filter.TransactionCode,
                Page = filter.Page,
                PageSize = filter.PageSize,
                SortBy = filter.SortBy,
                SortDescending = filter.SortDescending
            };

            // Get filtered payments from repository
            var result = await _orderRepository.GetPaymentsWithFilterAsync(filterModel);

            // Map to response DTO
            var response = new PaginatedResponseDto<PaymentFinalResponse>(
                _mapper.Map<List<PaymentFinalResponse>>(result.Items),
                result.CurrentPage,
                filter.PageSize,
                result.TotalItems
            );

            return ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>.Succeed(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>.Fail(ex.Message);
        }
    }

    // ✅ NEW: Create customer attendance for notification feature
    public async Task<bool> CreateCustomerAttendanceAsync(string eventId, string customerId)
    {
        try
        {
            var user = _mongoContext.Users.Find(u => u.UserId == Guid.Parse(customerId)).FirstOrDefault();
            customerId = user.AccountId;
            // Check if attendance already exists
            var existingAttendance = await _mongoContext.Attendances
                .Find(a => a.EventId == eventId && a.AccountId == customerId)
                .FirstOrDefaultAsync();

            if (existingAttendance != null)
            {
                return true; // Already exists
            }

            // Create new attendance record
            var attendance = new Attendance
            {
                AttendanceId = Guid.NewGuid(),
                EventId = eventId,
                AccountId = customerId,
                Role = Role.Customer,
                JoinedAt = DateTime.UtcNow,
                CheckedInAt = null
            };

            await _mongoContext.Attendances.InsertOneAsync(attendance);
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to create customer attendance: {ex.Message}");
            return false;
        }
    }

    // ✅ NEW: Update sold tickets count for event
    public async Task<bool> UpdateEventSoldTicketsCountAsync(string eventId, int incrementAmount)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var eventServiceUrl = _configuration["EventService:BaseUrl"] ?? "http://localhost:5001";
            
            var response = await client.PostAsync(
                $"{eventServiceUrl}/api/event/{eventId}/increment-sold-tickets?incrementAmount={incrementAmount}",
                null
            );

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine($"Successfully updated sold tickets count for event {eventId} by {incrementAmount}");
                return true;
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"Failed to update sold tickets count for event {eventId}: {errorContent}");
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating sold tickets count for event {eventId}: {ex.Message}");
            return false;
        }
    }

    // ✅ NEW: Update sold tickets count after successful payment
    public async Task<bool> UpdateSoldTicketsCountAfterPaymentAsync(string orderId)
    {
        try
        {
            // Get order details to calculate total tickets
            var order = await _orderRepository.GetByIdAsync(orderId);
            if (order == null)
            {
                Console.WriteLine($"Order {orderId} not found for updating sold tickets count");
                return false;
            }

            // Calculate total tickets from order items
            int totalTickets = order.Items?.Sum(item => item.Quantity) ?? 0;
            
            if (totalTickets > 0 && !string.IsNullOrEmpty(order.EventId))
            {
                return await UpdateEventSoldTicketsCountAsync(order.EventId, totalTickets);
            }

            return true; // No tickets to update
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error updating sold tickets count after payment for order {orderId}: {ex.Message}");
            return false;
        }
    }
    public async Task<bool> CreateNotificationAsync(string customerId, int status, string orderId)
    {
        var userConfig = await _orderRepository.GetUserConfigByUserIdAsync(customerId);
        if (userConfig?.Language == Language.Vie)
        {
            if(status == 0)
            {
                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = customerId,
                    NotificationTitle = "Thông báo thanh toán",
                    NotificationMessage = "Bạn vừa thanh toán thành công. Vui lòng kiểm tra Email hoặc trong 'Vé của tôi' để xem chi tiết. Mã Order: " + orderId,
                    NotificationType = NotificationType.GenerateTicket,
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                };
                await _mongoContext.Notifications.InsertOneAsync(notification);
            }
            if (status == 1)
            {
                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = customerId,
                    NotificationTitle = "Thông báo thanh toán",
                    NotificationMessage = "Thanh toán thành công. Nếu không thấy vé, hãy liên lạc với Quản lý sự kiện hoặc Ban quản trị hệ thống. Mã Order: " + orderId,
                    NotificationType = NotificationType.GenerateTicket,
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                };
                await _mongoContext.Notifications.InsertOneAsync(notification);
            }
            return true;
        }
        else
        {
            if (status == 0)
            {
                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = customerId,
                    NotificationTitle = "Payment Notification",
                    NotificationMessage = "You have successfully made a payment. Please check your Email or 'My Tickets' for details. Order Code: " + orderId,
                    NotificationType = NotificationType.GenerateTicket,
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                };
                await _mongoContext.Notifications.InsertOneAsync(notification);
            }
            if (status == 1)
            {
                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = customerId,
                    NotificationTitle = "Payment Notification",
                    NotificationMessage = "Payment successful. If you do not see your ticket, please contact the Event Manager or System Admin. Order Code: " + orderId,
                    NotificationType = NotificationType.GenerateTicket,
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false
                };
                await _mongoContext.Notifications.InsertOneAsync(notification);
            }
            return true;
        }
    }
}