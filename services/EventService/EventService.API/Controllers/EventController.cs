using EventService.Application.DTOs;
using EventService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EventService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EventController : ControllerBase
    {
        private readonly IEventService _eventService;

        public EventController(IEventService eventService)
        {
            _eventService = eventService;
        }

        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<EventResponseDto>> CreateEvent(CreateEventDto createEventDto)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return BadRequest(new { message = "Invalid token: missing user id" });
                }

                var result = await _eventService.CreateEventAsync(createEventDto, userId);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while creating the event", error = ex.Message });
            }
        }

        [HttpGet("{eventId}")]
        public async Task<ActionResult<EventResponseDto>> GetEvent(Guid eventId)
        {
            try
            {
                var result = await _eventService.GetEventByIdAsync(eventId);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving the event", error = ex.Message });
            }
        }

        [HttpGet("creator")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<List<EventResponseDto>>> GetEventsByCreator()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return BadRequest(new { message = "Invalid token: missing user id" });
                }

                var events = await _eventService.GetEventsByCreatorAsync(userId);
                return Ok(events);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving events", error = ex.Message });
            }
        }

        [HttpGet("pending")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<EventResponseDto>>> GetPendingEvents()
        {
            try
            {
                var events = await _eventService.GetPendingEventsAsync();
                return Ok(events);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving pending events", error = ex.Message });
            }
        }

        [HttpPost("{eventId}/approve")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<EventResponseDto>> ApproveEvent(Guid eventId, ApproveEventDto approveEventDto)
        {
            try
            {
                var adminId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(adminId))
                {
                    return BadRequest(new { message = "Invalid token: missing admin id" });
                }

                var result = await _eventService.ApproveEventAsync(eventId, approveEventDto, adminId);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while approving the event", error = ex.Message });
            }
        }

        [HttpPost("{eventId}/cancel")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult> CancelEvent(Guid eventId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    return BadRequest(new { message = "Invalid token: missing user id" });
                }

                await _eventService.CancelEventAsync(eventId, userId);
                return Ok(new { message = "Event cancelled successfully" });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while cancelling the event", error = ex.Message });
            }
        }

        [HttpGet("approved")]
        public async Task<ActionResult<List<EventResponseDto>>> GetApprovedEvents()
        {
            try
            {
                var events = await _eventService.GetApprovedEventsAsync();
                return Ok(events);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving approved events", error = ex.Message });
            }
        }

        [HttpGet("rejected")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<List<EventResponseDto>>> GetRejectedEvents()
        {
            try
            {
                var events = await _eventService.GetRejectedEventsAsync();
                return Ok(events);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving rejected events", error = ex.Message });
            }
        }

        [HttpGet("category/{categoryId}")]
        public async Task<ActionResult<List<EventResponseDto>>> GetEventsByCategory(string categoryId)
        {
            try
            {
                var events = await _eventService.GetEventsByCategoryAsync(categoryId);
                return Ok(events);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving events by category", error = ex.Message });
            }
        }

        [HttpGet("search")]
        public async Task<ActionResult<List<EventResponseDto>>> SearchEvents([FromQuery] string searchTerm)
        {
            try
            {
                var events = await _eventService.SearchEventsAsync(searchTerm);
                return Ok(events);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while searching events", error = ex.Message });
            }
        }
    }
} 