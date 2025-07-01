using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Common;
using NotificationService.Application.DTOs.Responses;
using NotificationService.Application.Interfaces;
using System.Security.Claims;

namespace NotificationService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("user/{userId}")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>>> GetUserNotifications(
            string userId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            // Kiểm tra quyền truy cập
            /*var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var isAdmin = User.IsInRole("Admin");

            if (currentUserId != userId && !isAdmin)
            {
                return Forbid();
            }*/

            var result = await _notificationService.GetUserNotificationsAsync(userId, page, pageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        [HttpGet("all")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>>> GetAllNotifications(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            var result = await _notificationService.GetAllNotificationsAsync(page, pageSize);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        // NEW: Mark notification as read
        [HttpPut("{notificationId}/read")]
        public async Task<ActionResult<ApiResponse<bool>>> MarkNotificationAsRead(string notificationId)
        {
            var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }

            var result = await _notificationService.MarkAsReadAsync(notificationId, currentUserId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        // NEW: Mark all notifications as read
        [HttpPut("user/{userId}/read-all")]
        public async Task<ActionResult<ApiResponse<bool>>> MarkAllNotificationsAsRead(string userId)
        {
            var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var isAdmin = User.IsInRole("Admin");

            if (currentUserId != userId && !isAdmin)
            {
                return Forbid();
            }

            var result = await _notificationService.MarkAllAsReadAsync(currentUserId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }
    }
} 