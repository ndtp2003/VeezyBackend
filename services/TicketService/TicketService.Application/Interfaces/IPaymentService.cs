using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Domain.Models;

namespace TicketService.Application.Interfaces;

public interface IPaymentService
{
    //Task<ApiResponse<PaymentResponse>> CreatePaymentAsync(string orderId);
    Task<ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>> GetAllPaymentAsync(PaginationRequestDto request);
    Task<ApiResponse<PaginatedResponseDto<PaymentFinalResponse>>> GetPaymentsWithFilterAsync(PaymentFilterDto filter);
    Task<ApiResponse<PaymentFinalResponse>> CreatePaymentVnPayAsync(PaymentFinalResponse payment);
    Task<ApiResponse<PaymentFinalResponse>> GetPaymentByOrderIdAsync(string orderId);
    Task<ApiResponse<PaymentFinalResponse>> GetPaymentByPaymentIdAsync(string paymentId);
    Task<ApiResponse<bool>> VerifyPaymentAsync(string orderId);
    Task<bool> CreateCustomerAttendanceAsync(string eventId, string customerId);
    Task<bool> UpdateEventSoldTicketsCountAsync(string eventId, int incrementAmount);
    Task<bool> UpdateSoldTicketsCountAfterPaymentAsync(string orderId);
    Task<bool> CreateNotificationAsync(string customerId, int status, string orderId);
} 