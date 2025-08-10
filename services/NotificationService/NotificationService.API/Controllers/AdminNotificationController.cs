using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using NotificationService.Application.Common;
using NotificationService.Application.DTOs.Responses;
using NotificationService.Application.Interfaces;
using Data.Mongo.Entities;
using SharedPref.Enums;
using SharedPref.Hubs;

namespace NotificationService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AdminNotificationController : ControllerBase
    {
        private readonly IAdminNotificationService _adminNotificationService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public AdminNotificationController(IAdminNotificationService adminNotificationService, IHubContext<NotificationHub> hubContext)
        {
            _adminNotificationService = adminNotificationService;
            _hubContext = hubContext;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<bool>>> CreateAdminNotification(CreateAdminNotificationRequest request)
        {
            var result = await _adminNotificationService.CreateAdminNotificationAsync(
                request.Title,
                request.Message,
                request.Type,
                request.TargetId,
                request.TargetType,
                request.SenderId);
            
            if (result.Flag)
            {
                // Send realtime notification to all admins (use the same group name as SharedPref.NotificationHub)
                await _hubContext.Clients.Group("Admins").SendAsync("OnAdminNotificationCreated", new
                {
                    Title = request.Title,
                    Message = request.Message,
                    Type = request.Type,
                    TargetId = request.TargetId,
                    CreatedAt = DateTime.UtcNow
                });
            }
            
            return Ok(result);
        }

        [HttpPost("test")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<bool>>> CreateTestAdminNotification()
        {
            var result = await _adminNotificationService.CreateAdminNotificationAsync(
                "Test Admin Notification",
                "This is a test notification to verify realtime functionality",
                AdminNotificationType.SystemAlert,
                null,
                null,
                "system");
            return Ok(result);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PaginatedResponseDto<AdminNotificationResponseDto>>>> GetAdminNotifications(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] bool? isRead = null)
        {
            var result = await _adminNotificationService.GetAdminNotificationsAsync(page, pageSize, isRead);
            return Ok(result);
        }

        [HttpGet("unread-count")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<int>>> GetUnreadCount()
        {
            var result = await _adminNotificationService.GetUnreadCountAsync();
            return Ok(result);
        }

        [HttpPut("{notificationId}/mark-read")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<bool>>> MarkAsRead(Guid notificationId)
        {
            var result = await _adminNotificationService.MarkAsReadAsync(notificationId);
            return Ok(result);
        }

        [HttpPut("mark-all-read")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<bool>>> MarkAllAsRead()
        {
            var result = await _adminNotificationService.MarkAllAsReadAsync();
            return Ok(result);
        }

        [HttpDelete("{notificationId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteNotification(Guid notificationId)
        {
            var result = await _adminNotificationService.DeleteNotificationAsync(notificationId);
            return Ok(result);
        }
    }

    public class CreateAdminNotificationRequest
    {
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public AdminNotificationType Type { get; set; }
        public string? TargetId { get; set; }
        public string? TargetType { get; set; }
        public string? SenderId { get; set; }
    }
}
