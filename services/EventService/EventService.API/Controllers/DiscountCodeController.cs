using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using EventService.Infrastructure.Services;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using System.Web;
using SharedPref.Enums;

namespace EventService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DiscountCodeController : ControllerBase
    {
        private readonly IDiscountCodeService _discountCodeService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public DiscountCodeController(IDiscountCodeService discountCodeService, IHubContext<NotificationHub> hubContext)
        {
            _discountCodeService = discountCodeService;
            _hubContext = hubContext;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<DiscountCodeResponseDto>>>> GetAllDiscountCodes(
            [FromQuery] string? searchTerm = null,
            [FromQuery] string? eventId = null,
            [FromQuery] DiscountType? discountType = null,
            [FromQuery] bool? isExpired = null,
            [FromQuery] bool? isAvailable = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool sortDescending = true)
        {
            // URL decode search term
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                searchTerm = HttpUtility.UrlDecode(searchTerm);
            }

            var filter = new DiscountCodeFilterDto
            {
                SearchTerm = searchTerm,
                EventId = eventId,
                DiscountType = discountType,
                IsExpired = isExpired,
                IsAvailable = isAvailable,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDescending = sortDescending
            };

            var result = await _discountCodeService.GetDiscountCodesWithFilterAsync(filter);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("DiscountCodeListFetched", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<DiscountCodeResponseDto>>> CreateDiscountCode(CreateDiscountCodeDto createDiscountCodeDto)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return BadRequest(ApiResponse<DiscountCodeResponseDto>.Fail(400, "Invalid token: missing user id"));
            }

            var result = await _discountCodeService.CreateDiscountCodeAsync(createDiscountCodeDto, userId);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("OnDiscountCodeCreated", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("{discountId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<DiscountCodeResponseDto>>> GetDiscountCode(Guid discountId)
        {
            var result = await _discountCodeService.GetDiscountCodeByIdAsync(discountId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("event/{eventId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<List<DiscountCodeResponseDto>>>> GetDiscountCodesByEvent(string eventId)
        {
            var result = await _discountCodeService.GetDiscountCodesByEventIdAsync(eventId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("event/{eventId}/active")]
        public async Task<ActionResult<ApiResponse<List<DiscountCodeResponseDto>>>> GetActiveDiscountCodes(string eventId)
        {
            var result = await _discountCodeService.GetActiveDiscountCodesAsync(eventId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPut("{discountId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<DiscountCodeResponseDto>>> UpdateDiscountCode(Guid discountId, UpdateDiscountCodeDto updateDiscountCodeDto)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return BadRequest(ApiResponse<DiscountCodeResponseDto>.Fail(400, "Invalid token: missing user id"));
            }

            var result = await _discountCodeService.UpdateDiscountCodeAsync(discountId, updateDiscountCodeDto, userId);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("OnDiscountCodeUpdated", result.Data);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpDelete("{discountId}")]
        [Authorize(Roles = "Admin,EventManager")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteDiscountCode(Guid discountId)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }

            var result = await _discountCodeService.DeleteDiscountCodeAsync(discountId, userId);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("OnDiscountCodeDeleted", discountId);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("validate")]
        public async Task<ActionResult<ApiResponse<DiscountValidationResponseDto>>> ValidateDiscountCode(ValidateDiscountCodeDto validateDiscountCodeDto)
        {
            var result = await _discountCodeService.ValidateDiscountCodeAsync(validateDiscountCodeDto);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("OnDiscountCodeValidated", validateDiscountCodeDto.Code);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpPost("use")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<bool>>> UseDiscountCode([FromBody] UseDiscountCodeRequest request)
        {
            var result = await _discountCodeService.UseDiscountCodeAsync(request.EventId, request.Code);
            if (result.Flag)
            {
                await _hubContext.Clients.All.SendAsync("OnDiscountCodeUsed", request.Code);
            }
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }
    }

    public class UseDiscountCodeRequest
    {
        public string EventId { get; set; } = null!;
        public string Code { get; set; } = null!;
    }
} 