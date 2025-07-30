using TicketService.Application.Common;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Interfaces;

public interface IOrderService
{
    Task<ApiResponse<OrderResponse>> GetByIdAsync(string id);
    Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetAllAsync(PaginationRequestDto request);
    Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetByCustomerIdAsync(string customerId, PaginationRequestDto request);
    Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetByEventIdAsync(string eventId, PaginationRequestDto request);
    Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetOrdersWithFilterAsync(OrderFilterDto filter);
    Task<ApiResponse<OrderResponse>> CreateAsync(CreateOrderRequest request);
    Task<ApiResponse<OrderResponse>> UpdateStatusAsync(string id, string status);
    Task<ApiResponse<bool>> DeleteAsync(string id);
    Task<ApiResponse<bool>> CreateFaceLogAsync(FaceLogRequest request);
    Task<ApiResponse<string>> GetUserIdByAccountIdAsync(Guid accountId);
} 