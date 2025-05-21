using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Application.Common;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrderController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet("{id}")]
    public async Task<ApiResponse<OrderResponse>> GetById(string id)
    {
        return await _orderService.GetByIdAsync(id);
    }

    [HttpGet]
    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetAll([FromQuery] PaginationRequestDto pagination)
    {
        return await _orderService.GetAllAsync(pagination);
    }

    [HttpGet("customer/{customerId}")]
    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetByCustomerId(string customerId, [FromQuery] PaginationRequestDto pagination)
    {
        return await _orderService.GetByCustomerIdAsync(customerId, pagination);
    }

    [HttpGet("event/{eventId}")]
    public async Task<ApiResponse<PaginatedResponseDto<OrderResponse>>> GetByEventId(string eventId, [FromQuery] PaginationRequestDto pagination)
    {
        return await _orderService.GetByCustomerIdAsync(eventId, pagination);
    }

    [HttpPost]
    [Authorize]
    public async Task<ApiResponse<OrderResponse>> Create([FromBody] CreateOrderRequest request)
    {
        return await _orderService.CreateAsync(request);
    }

    [HttpPut("{id}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<OrderResponse>> UpdateStatus(string id, [FromBody] UpdateOrderStatusRequest request)
    {
        return await _orderService.UpdateStatusAsync(id, request.Status.ToString());
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ApiResponse<bool>> Delete(string id)
    {
        return await _orderService.DeleteAsync(id);
    }
} 