using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Common;
using NotificationService.Application.DTOs.Responses;
using NotificationService.Application.Interfaces;
using Data.Mongo.Entities;

namespace NotificationService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminNotificationController : ControllerBase
    {
        private readonly IAdminNotificationService _adminNotificationService;

        public AdminNotificationController(IAdminNotificationService adminNotificationService)
        {
            _adminNotificationService = adminNotificationService;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<List<AdminNotificationResponseDto>>>> GetAdminNotifications(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] bool? isRead = null)
        {
            var result = await _adminNotificationService.GetAdminNotificationsAsync(page, pageSize, isRead);
            return Ok(result);
        }

        [HttpGet("unread-count")]
        public async Task<ActionResult<ApiResponse<int>>> GetUnreadCount()
        {
            var result = await _adminNotificationService.GetUnreadCountAsync();
            return Ok(result);
        }

        [HttpPut("{notificationId}/mark-read")]
        public async Task<ActionResult<ApiResponse<bool>>> MarkAsRead(Guid notificationId)
        {
            var result = await _adminNotificationService.MarkAsReadAsync(notificationId);
            return Ok(result);
        }

        [HttpPut("mark-all-read")]
        public async Task<ActionResult<ApiResponse<bool>>> MarkAllAsRead()
        {
            var result = await _adminNotificationService.MarkAllAsReadAsync();
            return Ok(result);
        }

        [HttpDelete("{notificationId}")]
        public async Task<ActionResult<ApiResponse<bool>>> DeleteNotification(Guid notificationId)
        {
            var result = await _adminNotificationService.DeleteNotificationAsync(notificationId);
            return Ok(result);
        }
    }
} 