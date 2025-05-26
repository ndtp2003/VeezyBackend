using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;

namespace TicketService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TicketIssuedController : ControllerBase
{
    private readonly ITicketIssuedService _ticketIssuedService;

    public TicketIssuedController(ITicketIssuedService ticketIssuedService)
    {
        _ticketIssuedService = ticketIssuedService;
    }

    [HttpPost("generate/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GenerateTickets(string orderId)
    {
        return await _ticketIssuedService.GenerateTicketsAsync(orderId);
    }

    [HttpGet("{issuedId}")]
    public async Task<ApiResponse<TicketIssuedResponse>> GetById(string issuedId)
    {
        return await _ticketIssuedService.GetByIdAsync(issuedId);
    }

    [HttpGet("order/{orderId}")]
    [Authorize]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetByOrderId(string orderId)
    {
        return await _ticketIssuedService.GetByOrderIdAsync(orderId);
    }

    [HttpGet("event/{eventId}")]
    [Authorize]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetByEventId(string eventId)
    {
        return await _ticketIssuedService.GetByEventIdAsync(eventId);
    }

    [HttpGet("qr/{qrCode}")]
    public async Task<ApiResponse<TicketIssuedResponse>> GetByQrCode(string qrCode)
    {
        return await _ticketIssuedService.GetByQrCodeAsync(qrCode);
    }

    [HttpGet("email/{email}")]
    [Authorize]
    public async Task<ApiResponse<List<TicketIssuedResponse>>> GetByEmail(string email)
    {
        return await _ticketIssuedService.GetByEmailAsync(email);
    }
} 