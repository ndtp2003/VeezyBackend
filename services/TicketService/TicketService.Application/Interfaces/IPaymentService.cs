using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Interfaces;

public interface IPaymentService
{
    Task<ApiResponse<PaymentResponse>> CreatePaymentAsync(string orderId);
    Task<ApiResponse<PaymentResponse>> GetPaymentStatusAsync(string orderId);
    Task<ApiResponse<bool>> VerifyPaymentAsync(string orderId);
} 