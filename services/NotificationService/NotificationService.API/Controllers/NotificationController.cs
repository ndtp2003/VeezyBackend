using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using NotificationService.Application.Common;
using NotificationService.Application.DTOs.Responses;
using NotificationService.Application.Interfaces;
using SharedPref.Hubs;
using System.Security.Claims;

namespace NotificationService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationController(INotificationService notificationService, IHubContext<NotificationHub> hubContext)
        {
            _notificationService = notificationService;
            _hubContext = hubContext;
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
            
            // Send realtime update to user
            await _hubContext.Clients.User(userId).SendAsync("UserNotificationsFetched", result.Data);
            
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
            
            // Send realtime update to admin group
            await _hubContext.Clients.Group("AdminGroup").SendAsync("AllNotificationsFetched", result.Data);
            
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
            
            // Send realtime update to user
            await _hubContext.Clients.User(userId).SendAsync("NotificationRead", new { notificationId, userId });
            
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
            
            // Send realtime update to user
            await _hubContext.Clients.User(userId).SendAsync("AllNotificationsRead", userId);
            
            return Ok(result);
        }

        // Model cho request gửi thông báo theo vai trò
        public class SendNotificationByRolesRequest
        {
            public string Title { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
            public List<int>? Roles { get; set; } = new(); // List<int> theo enum Role
            public bool SendEmail { get; set; } = false;
        }

        [HttpPost("roles")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<string>>> SendNotificationByRoles([FromBody] SendNotificationByRolesRequest request)
        {
            if(request.Title == string.Empty || request.Message == string.Empty)
                return BadRequest(ApiResponse<string>.Fail(400, "Title and message cannot be empty"));
            var userIds = await _notificationService.GetUserIdsByRolesAsync(request.Roles);
            if (!userIds.Any())
                return Ok(ApiResponse<string>.Success("", "No users found for the selected roles"));
            var (senderId, senderName) = GetSenderInfo();
            var result = await _notificationService.QueueNotificationBatchAsync(
                userIds,
                request.Title,
                request.Message,
                SharedPref.Enums.NotificationType.Other,
                senderId,
                senderName,
                200,
                request.SendEmail // truyền đúng flag
            );
            return Ok(result);
        }

        // Model cho request gửi thông báo cho các vai trò trong event
        public class SendNotificationByEventAttendanceRequest
        {
            public string EventId { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
            public List<int>? Roles { get; set; } = new(); // List<int> theo enum Role
            public bool SendEmail { get; set; } = false;
        }

        [HttpPost("event-attendance")]
        [Authorize(Roles = "EventManager")]
        public async Task<ActionResult<ApiResponse<string>>> SendNotificationByEventAttendance([FromBody] SendNotificationByEventAttendanceRequest request)
        {
            if (request.Title == string.Empty || request.Message == string.Empty || request.EventId == string.Empty)
                return BadRequest(ApiResponse<string>.Fail(400, "Title, message and eventId cannot be empty"));
            var userIds = await _notificationService.GetUserIdsByEventAttendanceAsync(request.EventId, request.Roles);
            if (!userIds.Any())
                return Ok(ApiResponse<string>.Success("", "No users found for the selected roles in this event"));
            var (senderId, senderName) = GetSenderInfo();
            var result = await _notificationService.QueueNotificationBatchAsync(
                userIds,
                request.Title,
                request.Message,
                SharedPref.Enums.NotificationType.Other,
                senderId,
                senderName,
                200,
                request.SendEmail // truyền đúng flag
            );
            return Ok(result);
        }

        // Model cho request gửi thông báo cho user follow event (wishlist)
        public class SendNotificationByEventWishlistRequest
        {
            public string EventId { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
            public bool SendEmail { get; set; } = false;
        }

        [HttpPost("event-wishlist")]
        [Authorize(Roles = "EventManager")]
        public async Task<ActionResult<ApiResponse<string>>> SendNotificationByEventWishlist([FromBody] SendNotificationByEventWishlistRequest request)
        {
            if (request.Title == string.Empty || request.Message == string.Empty || request.EventId == string.Empty)
                return BadRequest(ApiResponse<string>.Fail(400, "Title, message, eventId cannot be empty"));
            var userIds = await _notificationService.GetUserIdsByEventWishlistAsync(request.EventId);
            if (!userIds.Any())
                return Ok(ApiResponse<string>.Success("", "No users found following this event"));
            var (senderId, senderName) = GetSenderInfo();
            var result = await _notificationService.QueueNotificationBatchAsync(
                userIds,
                request.Title,
                request.Message,
                SharedPref.Enums.NotificationType.Other,
                senderId,
                senderName,
                200,
                request.SendEmail // truyền đúng flag
            );
            return Ok(result);
        }

        // Model cho request gửi thông báo cho user follow event manager
        public class SendNotificationByEventFollowersRequest
        {
            public string EventManagerId { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
            public bool SendEmail { get; set; } = false;
        }

        [HttpPost("event-followers")]
        [Authorize(Roles = "EventManager")]
        public async Task<ActionResult<ApiResponse<string>>> SendNotificationByEventFollowers([FromBody] SendNotificationByEventFollowersRequest request)
        {
            if (request.Title == string.Empty || request.Message == string.Empty || request.EventManagerId == string.Empty)
                return BadRequest(ApiResponse<string>.Fail(400, "Title, message and eventManagerId cannot be empty"));
            var userIds = await _notificationService.GetUserIdsByEventFollowersAsync(request.EventManagerId);
            if (!userIds.Any())
                return Ok(ApiResponse<string>.Success("", "No users found following this event manager"));
            var (senderId, senderName) = GetSenderInfo();
            var result = await _notificationService.QueueNotificationBatchAsync(
                userIds,
                request.Title,
                request.Message,
                SharedPref.Enums.NotificationType.Other,
                senderId,
                senderName,
                200,
                request.SendEmail // truyền đúng flag
            );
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

        private (string? senderId, string? senderName) GetSenderInfo()
        {
            var accountIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountIdClaim))
            {
                return (null, null);
            }
            // Map accountId to userId using notificationService
            var userTask = _notificationService.GetUserByAccountId(accountIdClaim);
            userTask.Wait();
            var user = userTask.Result;
            if (user == null)
                return (null, null);
            return (user.Value.UserId, user.Value.FullName);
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