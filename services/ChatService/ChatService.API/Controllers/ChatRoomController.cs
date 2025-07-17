using Microsoft.AspNetCore.Mvc;
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;

namespace ChatService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatRoomController : ControllerBase
    {
        private readonly IChatRoomService _chatRoomService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public ChatRoomController(IChatRoomService chatRoomService, IHubContext<NotificationHub> hubContext)
        {
            _chatRoomService = chatRoomService;
            _hubContext = hubContext;
        }

        // Tạo phòng chat riêng giữa 2 user (customer ↔ admin, customer ↔ event manager)
        [HttpPost("private")]
        public async Task<ActionResult<ChatRoomResponseDto>> CreatePrivateRoom([FromBody] CreatePrivateRoomDto dto)
        {
            var result = await _chatRoomService.CreatePrivateRoomAsync(dto.UserId1, dto.UserId2);
            if (result != null)
            {
                await _hubContext.Clients.All.SendAsync("OnChatRoomCreated", result);
            }
            return Ok(result);
        }

        // Tạo room chat group cho event (gọi khi event được xác nhận thành công)
        [HttpPost("event")]
        public async Task<ActionResult<ChatRoomResponseDto>> CreateEventRoom([FromBody] CreateEventRoomDto dto)
        {
            var result = await _chatRoomService.CreateEventRoomAsync(dto);
            if (result != null)
            {
                await _hubContext.Clients.All.SendAsync("OnChatRoomCreated", result);
            }
            return Ok(result);
        }

        // Xóa room chat group khi event bị xóa
        [HttpDelete("event/{eventId}")]
        public async Task<ActionResult<bool>> DeleteEventRoom(string eventId)
        {
            var result = await _chatRoomService.DeleteEventRoomAsync(eventId);
            if (result)
            {
                await _hubContext.Clients.All.SendAsync("OnChatRoomDeleted", eventId);
            }
            return Ok(result);
        }

        // Lấy danh sách phòng chat của user
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<List<ChatRoomResponseDto>>> GetUserChatRooms(string userId)
        {
            var result = await _chatRoomService.GetUserChatRoomsAsync(userId);
            return Ok(result);
        }

        // Lấy thông tin room
        [HttpGet("{roomId}")]
        public async Task<ActionResult<ChatRoomResponseDto>> GetChatRoom(string roomId)
        {
            var result = await _chatRoomService.GetChatRoomByIdAsync(roomId);
            return Ok(result);
        }

        // Lấy thành viên room
        [HttpGet("{roomId}/participants")]
        public async Task<ActionResult<List<ChatParticipantDto>>> GetRoomParticipants(string roomId)
        {
            var result = await _chatRoomService.GetRoomParticipantsAsync(roomId);
            return Ok(result);
        }

        public class SetCoLeadersRequest { public List<string> CoLeaderIds { get; set; } = new List<string>(); }

        [HttpPost("{roomId}/co-leaders")]
        public async Task<ActionResult<bool>> SetCoLeaders(string roomId, [FromQuery] string ownerId, [FromBody] SetCoLeadersRequest req)
        {
            try
            {
                var result = await _chatRoomService.SetCoLeadersAsync(roomId, ownerId, req.CoLeaderIds);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("admin-chat")]
        public async Task<ActionResult<ChatRoomResponseDto>> CreateChatWithAdmin()
        {
            var logger = HttpContext.RequestServices.GetRequiredService<ILogger<ChatRoomController>>();
            logger.LogInformation("[admin-chat] Hit endpoint. User.Identity.IsAuthenticated={IsAuth}", User?.Identity?.IsAuthenticated);
            foreach (var claim in User.Claims)
                logger.LogInformation("[admin-chat] Claim: {Type} = {Value}", claim.Type, claim.Value);
            var accountId = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            logger.LogInformation("[admin-chat] Extracted accountId={AccountId}", accountId);
            if (string.IsNullOrEmpty(accountId)) {
                logger.LogWarning("[admin-chat] accountId is null or empty. Returning Unauthorized.");
                return Unauthorized();
            }
            var userId = await _chatRoomService.GetUserIdByAccountIdAsync(accountId);
            logger.LogInformation("[admin-chat] Mapped accountId to userId={UserId}", userId);
            if (string.IsNullOrEmpty(userId)) {
                logger.LogWarning("[admin-chat] userId not found for accountId={AccountId}. Returning NotFound.", accountId);
                return NotFound(new { message = "User not found" });
            }
            logger.LogInformation("[admin-chat] Creating private room with all admins for userId={UserId}", userId);
            var result = await _chatRoomService.CreatePrivateRoomWithAllAdminsAsync(userId);
            if (result == null)
            {
                logger.LogWarning("[admin-chat] Room creation result is null!");
            }
            else
            {
                logger.LogInformation("[admin-chat] Room created: Id={Id}, Name={Name}, Type={Type}, CreatedByUserId={CreatedByUserId}, Participants={ParticipantCount}, UnreadCount={UnreadCount}, LastMessageId={LastMessageId}, CoLeaderIds=[{CoLeaderIds}]", 
                    result.Id, result.Name, result.Type, result.CreatedByUserId, result.Participants?.Count ?? 0, result.UnreadCount, result.LastMessageId, string.Join(",", result.CoLeaderIds ?? new List<string>()));
            }
            return Ok(result);
        }
    }
} 