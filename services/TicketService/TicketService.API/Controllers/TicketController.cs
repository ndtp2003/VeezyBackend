using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketService.Application.DTOs;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Application.Common;

namespace TicketService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TicketController : ControllerBase
    {
        private readonly ITicketService _ticketService;

        public TicketController(ITicketService ticketService)
        {
            _ticketService = ticketService;
        }

        [HttpGet("{id}")]
        public async Task<ApiResponse<TicketResponse>> GetById(string id)
        {
            return await _ticketService.GetByIdAsync(id);
        }

        [HttpGet]
        public async Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> GetAll([FromQuery] PaginationRequestDto pagination)
        {
            return await _ticketService.GetAllAsync(pagination);
        }

        [HttpGet("event/{eventId}")]
        public async Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> GetByEventId(string eventId, [FromQuery] PaginationRequestDto pagination)
        {
            return await _ticketService.GetByEventIdAsync(eventId, pagination);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ApiResponse<TicketResponse>> Create([FromBody] CreateTicketRequest request)
        {
            var creatorId = User.FindFirst("sub")?.Value;
            return await _ticketService.CreateAsync(request, creatorId);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ApiResponse<TicketResponse>> Update(string id, [FromBody] CreateTicketRequest request)
        {
            return await _ticketService.UpdateAsync(id, request);
        }

        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ApiResponse<TicketResponse>> UpdateStatus(string id, [FromBody] UpdateTicketStatusRequest request)
        {
            return await _ticketService.UpdateStatusAsync(id, request.Status);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ApiResponse<bool>> Delete(string id)
        {
            return await _ticketService.DeleteAsync(id);
        }

        [HttpGet("search")]
        public async Task<ApiResponse<PaginatedResponseDto<TicketResponse>>> Search(
            [FromQuery] TicketSearchCriteria criteria,
            [FromQuery] PaginationRequestDto pagination)
        {
            return await _ticketService.SearchTicketsAsync(criteria, pagination);
        }
    }
} 