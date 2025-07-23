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
        [Authorize]
        public async Task<ActionResult<ApiResponse<bool>>> MarkNotificationAsRead(string notificationId, string userId)
        {
            var result = await _notificationService.MarkAsReadAsync(notificationId, userId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        // NEW: Mark all notifications as read
        [HttpPut("user/{userId}/read-all")]
        [Authorize]
        public async Task<ActionResult<ApiResponse<bool>>> MarkAllNotificationsAsRead(string userId)
        {
            var result = await _notificationService.MarkAllAsReadAsync(userId);
            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }

        // NEW: Send chat message notification (for ChatService)
        [HttpPost("chat-message")]
        [AllowAnonymous] // Allow ChatService to call without auth
        public async Task<ActionResult<ApiResponse<bool>>> SendChatMessageNotification([FromBody] ChatMessageNotificationRequest request)
        {
            try
            {
                var result = await _notificationService.SendChatMessageNotificationAsync(
                    request.UserIds,
                    request.ChatRoomId,
                    request.SenderId,
                    request.SenderName,
                    request.MessagePreview,
                    request.RedirectUrl);

                if (result.Flag)
                {
                    return Ok(result);
                }
                return StatusCode(result.Code, result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<bool>.Fail(500, $"Error sending chat message notification: {ex.Message}"));
            }
        }
    }

    // DTO for chat message notification request
    public class ChatMessageNotificationRequest
    {
        public IEnumerable<string> UserIds { get; set; } = new List<string>();
        public string ChatRoomId { get; set; } = string.Empty;
        public string SenderId { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string MessagePreview { get; set; } = string.Empty;
        public string? RedirectUrl { get; set; }
    }
} 