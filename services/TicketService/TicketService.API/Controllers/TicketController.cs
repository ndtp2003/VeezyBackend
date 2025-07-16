using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketService.Application.DTOs;
using TicketService.Application.DTOs.Requests;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using TicketService.Application.Common;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;

namespace TicketService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TicketController : ControllerBase
    {
        private readonly ITicketService _ticketService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public TicketController(ITicketService ticketService, IHubContext<NotificationHub> hubContext)
        {
            _ticketService = ticketService;
            _hubContext = hubContext;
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
            var result = await _ticketService.CreateAsync(request, creatorId);
            if (result.Success)
            {
                await _hubContext.Clients.All.SendAsync("OnTicketCreated", result.Data);
            }
            return result;
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ApiResponse<TicketResponse>> Update(string id, [FromBody] CreateTicketRequest request)
        {
            var result = await _ticketService.UpdateAsync(id, request);
            if (result.Success)
            {
                await _hubContext.Clients.All.SendAsync("OnTicketUpdated", result.Data);
            }
            return result;
        }

        [HttpPut("{id}/status")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ApiResponse<TicketResponse>> UpdateStatus(string id, [FromBody] UpdateTicketStatusRequest request)
        {
            var result = await _ticketService.UpdateStatusAsync(id, request.Status);
            if (result.Success)
            {
                await _hubContext.Clients.All.SendAsync("OnTicketStatusUpdated", result.Data);
            }
            return result;
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ApiResponse<bool>> Delete(string id)
        {
            var result = await _ticketService.DeleteAsync(id);
            if (result.Success)
            {
                await _hubContext.Clients.All.SendAsync("OnTicketDeleted", id);
            }
            return result;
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