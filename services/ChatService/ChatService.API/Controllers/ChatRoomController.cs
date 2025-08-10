using Microsoft.AspNetCore.Mvc;
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using ChatService.API.Hubs;

namespace ChatService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatRoomController : ControllerBase
    {
        private readonly IChatRoomService _chatRoomService;
        private readonly IHubContext<ChatHub> _chatHubContext;
        private readonly IChatNotificationService _chatNotificationService;

        public ChatRoomController(
            IChatRoomService chatRoomService, 
            IHubContext<ChatHub> chatHubContext,
            IChatNotificationService chatNotificationService)
        {
            _chatRoomService = chatRoomService;
            _chatHubContext = chatHubContext;
            _chatNotificationService = chatNotificationService;
        }


        // Update chat room mode (AI/Human)
        [HttpPut("{roomId}/mode")]
        public async Task<ActionResult<ChatRoomResponseDto>> UpdateRoomMode(string roomId, [FromBody] string mode)
        {
            try
            {
                Console.WriteLine($"[UpdateRoomMode] Received request: roomId={roomId}, mode={mode}");
                
                if (!Enum.TryParse<SharedPref.Enums.ChatRoomMode>(mode, true, out var parsedMode))
                {
                    Console.WriteLine($"[UpdateRoomMode] Invalid mode value: {mode}");
                    return BadRequest("Invalid mode value. Use 'AI' or 'Human'.");
                }
                
                // Get current user info for changedBy field and detailed logging
                var accountId = HttpContext.User?.FindFirst("accountId")?.Value ?? 
                               HttpContext.User?.FindFirst("sub")?.Value ?? 
                               HttpContext.User?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;
                
                var userRole = HttpContext.User?.FindFirst("http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value;
                var userName = HttpContext.User?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name")?.Value;
                               
                Console.WriteLine($"[UpdateRoomMode] AccountId from JWT: {accountId}");
                Console.WriteLine($"[UpdateRoomMode] UserRole: {userRole}, UserName: {userName}");
                
                // Check if user has permission to update room mode (admin or room participant)
                bool isAdmin = userRole == "Admin";
                
                if (!isAdmin)
                {
                    // Check accountId is not null
                    if (string.IsNullOrEmpty(accountId))
                    {
                        Console.WriteLine($"[UpdateRoomMode] AccountId is null or empty");
                        return Unauthorized("Account ID not found in token");
                    }
                    
                    // Get userId from accountId
                    var userId = await _chatRoomService.GetUserIdByAccountIdAsync(accountId);
                    if (string.IsNullOrEmpty(userId))
                    {
                        Console.WriteLine($"[UpdateRoomMode] User not found for accountId: {accountId}");
                        return Unauthorized("User not found");
                    }
                    
                    // If not admin, check if user is a participant in the room
                    bool isParticipant = await _chatRoomService.IsUserInRoomAsync(roomId, userId);
                    if (!isParticipant)
                    {
                        Console.WriteLine($"[UpdateRoomMode] Access denied. User {userId} is not a participant of room {roomId}");
                        return Forbid("Only room participants can update chat room mode");
                    }
                    
                    Console.WriteLine($"[UpdateRoomMode] User {userId} is a participant of room {roomId} - access granted");
                }
                
                var updatedRoom = await _chatRoomService.UpdateRoomModeAsync(roomId, parsedMode);
                Console.WriteLine($"[UpdateRoomMode] Room updated successfully: {updatedRoom.Id}, new mode: {updatedRoom.Mode}");
                
                // Broadcast with same format as ChatHub for consistency
                var broadcastPayload = new { 
                    roomId = updatedRoom.Id, 
                    mode = updatedRoom.Mode.ToString(),
                    changedBy = accountId ?? "Admin",
                    changedByName = userName ?? "Administrator",
                    timestamp = DateTime.UtcNow
                };
                
                Console.WriteLine($"[UpdateRoomMode] Broadcasting OnModeChanged to all clients with payload: {System.Text.Json.JsonSerializer.Serialize(broadcastPayload)}");
                
                // Broadcast to both room group and all clients via ChatHub
                // Use proper case method name for SignalR compatibility
                await _chatHubContext.Clients.Group(roomId).SendAsync("OnModeChanged", broadcastPayload);
                await _chatHubContext.Clients.All.SendAsync("OnModeChanged", broadcastPayload);
                
                Console.WriteLine("[UpdateRoomMode] SignalR broadcast completed");
                
                return Ok(updatedRoom);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UpdateRoomMode] Exception: {ex.Message}");
                Console.WriteLine($"[UpdateRoomMode] StackTrace: {ex.StackTrace}");
                return BadRequest($"Error updating room mode: {ex.Message}");
            }
        }

        // Migration endpoint to update all existing rooms to AI mode
        [HttpPost("migrate-to-ai")]
        [Authorize(Roles = "Admin")] // Only admins can run migrations
        public async Task<ActionResult> MigrateExistingRoomsToAI()
        {
            try
            {
                var updatedCount = await _chatRoomService.MigrateExistingRoomsToAIModeAsync();
                return Ok(new { message = $"Successfully updated {updatedCount} chat rooms to AI mode" });
            }
            catch (Exception ex)
            {
                return BadRequest($"Migration failed: {ex.Message}");
            }
        }

        // Tạo phòng chat riêng giữa 2 user (customer ↔ admin, customer ↔ event manager)
        [HttpPost("private")]
        public async Task<ActionResult<ChatRoomResponseDto>> CreatePrivateRoom([FromBody] CreatePrivateRoomDto dto)
        {
            var result = await _chatRoomService.CreatePrivateRoomAsync(dto.UserId1, dto.UserId2);
            if (result != null)
            {
                await _chatHubContext.Clients.All.SendAsync("OnChatRoomCreated", result);
            }
            return Ok(result);
        }

        // Tạo phòng chat giữa user và event managers của event
        [HttpPost("User-EventManager")]
        public async Task<ActionResult<ChatRoomResponseDto>> CreateUserEventManagerRoom([FromBody] CreateUserEventManagerRoomDto dto)
        {
            var logger = HttpContext.RequestServices.GetRequiredService<ILogger<ChatRoomController>>();
            logger.LogInformation("[User-EventManager] Hit endpoint. User.Identity.IsAuthenticated={IsAuth}", User?.Identity?.IsAuthenticated);
            
            var accountId = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            logger.LogInformation("[User-EventManager] Extracted accountId={AccountId}", accountId);
            
            if (string.IsNullOrEmpty(accountId))
            {
                logger.LogWarning("[User-EventManager] accountId is null or empty. Returning Unauthorized.");
                return Unauthorized();
            }

            var userId = await _chatRoomService.GetUserIdByAccountIdAsync(accountId);
            logger.LogInformation("[User-EventManager] Mapped accountId to userId={UserId}", userId);
            
            if (string.IsNullOrEmpty(userId))
            {
                logger.LogWarning("[User-EventManager] userId not found for accountId={AccountId}. Returning NotFound.", accountId);
                return NotFound(new { message = "User not found" });
            }

            logger.LogInformation("[User-EventManager] Creating user-event manager room for userId={UserId}, eventId={EventId}", userId, dto.EventId);
            
            var result = await _chatRoomService.CreateUserEventManagerRoomAsync(dto.EventId, userId);
            if (result != null)
            {
                // Thông báo room được tạo
                await _chatNotificationService.NotifyRoomCreated(result.Id, result);
                logger.LogInformation("[User-EventManager] Room created: Id={Id}, Name={Name}", result.Id, result.Name);
                
                // Thông báo cho tất cả participants về room mới
                foreach (var participant in result.Participants)
                {
                    await _chatNotificationService.NotifyUserJoinedRoom(participant.UserId, new
                    {
                        RoomId = result.Id,
                        RoomName = result.Name,
                        RoomType = result.Type.ToString(),
                        EventId = result.EventId,
                        ParticipantCount = result.Participants.Count,
                        JoinedAt = DateTime.UtcNow
                    });
                    logger.LogInformation("[User-EventManager] Notified participant {UserId} about joining room {RoomId}", 
                        participant.UserId, result.Id);
                }
            }
            else
            {
                logger.LogWarning("[User-EventManager] Room creation result is null!");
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

        [HttpPost("admin-chat")]
        public async Task<ActionResult<ChatRoomResponseDto>> CreateChatWithAdmin()
        {
            var logger = HttpContext.RequestServices.GetRequiredService<ILogger<ChatRoomController>>();
            logger.LogInformation("[admin-chat] Hit endpoint. User.Identity.IsAuthenticated={IsAuth}", User?.Identity?.IsAuthenticated);
            if (User?.Claims != null)
            {
                foreach (var claim in User.Claims)
                    logger.LogInformation("[admin-chat] Claim: {Type} = {Value}", claim.Type, claim.Value);
            }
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
                
                // Only broadcast notification if this is a new chat (no messages yet)
                // This ensures admin gets notified only for genuinely new support requests
                if (string.IsNullOrEmpty(result.LastMessageId))
                {
                    logger.LogInformation("[admin-chat] New chat room detected (no messages), broadcasting OnChatRoomCreated notification for room {RoomId}", result.Id);
                    await _chatNotificationService.NotifyRoomCreated(result.Id, result);
                }
                else
                {
                    logger.LogInformation("[admin-chat] Existing chat room returned (has messages), skipping notification for room {RoomId}", result.Id);
                }
            }
            return Ok(result);
        }

        // NEW: Lấy toàn bộ chat room giữa user và admin (admin only)
        [HttpGet("admin/user-admin-rooms")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<ChatRoomWithUserRoleDto>>> GetAllUserAdminChatRooms()
        {
            var result = await _chatRoomService.GetAllUserAdminChatRoomsAsync();
            return Ok(result);
        }

        // NEW: Lấy toàn bộ chat room cho event manager (event manager only)
        [HttpGet("eventmanager/rooms")]
        [Authorize(Roles = "EventManager")]
        public async Task<ActionResult<List<ChatRoomWithUserRoleDto>>> GetEventManagerChatRooms()
        {
            try
            {
                // Get AccountId from JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(accountId))
                {
                    return Unauthorized("AccountId not found in token");
                }

                var result = await _chatRoomService.GetEventManagerChatRoomsAsync(accountId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error fetching event manager chat rooms: {ex.Message}");
            }
        }

        // NEW: Lấy tất cả chat rooms của một event cụ thể (chỉ event manager của event đó và admin)
        [HttpGet("event/{eventId}")]
        public async Task<ActionResult<List<ChatRoomResponseDto>>> GetEventChatRooms(string eventId)
        {
            var logger = HttpContext.RequestServices.GetRequiredService<ILogger<ChatRoomController>>();
            
            try
            {
                logger.LogInformation("[GetEventChatRooms] Starting request for eventId: {EventId}", eventId);
                
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
                
                logger.LogInformation("[GetEventChatRooms] User - AccountId: {AccountId}, Role: {Role}", accountId, userRole);
                
                if (string.IsNullOrEmpty(accountId))
                {
                    logger.LogWarning("[GetEventChatRooms] AccountId not found in JWT token");
                    return Unauthorized("AccountId not found in token");
                }

                // For development convenience, support a special eventId to return all rooms this EM can access
                // so the frontend can still show rooms list without a specific event selected
                var normalizedEventId = eventId?.Trim();
                if (string.Equals(normalizedEventId, "event-manager-global", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(normalizedEventId, "global", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(normalizedEventId, "all", StringComparison.OrdinalIgnoreCase))
                {
                    logger.LogInformation("[GetEventChatRooms] Special eventId '{EventId}' detected - returning global event manager rooms", normalizedEventId);
                }

                var result = await _chatRoomService.GetEventChatRoomsAsync(normalizedEventId!, accountId);
                if (result == null || result.Count == 0)
                {
                    logger.LogWarning("[GetEventChatRooms] No chat rooms found for event {EventId}", eventId);
                    return Ok(new List<ChatRoomResponseDto>()); // Trả về empty list thay vì 404
                }

                logger.LogInformation("[GetEventChatRooms] Successfully retrieved {Count} chat rooms for event {EventId}", result.Count, eventId);
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                logger.LogWarning("[GetEventChatRooms] Unauthorized access for accountId {AccountId} to event {EventId}: {Message}", 
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value, eventId, ex.Message);
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[GetEventChatRooms] Error fetching event chat rooms for event {EventId}: {Message}", eventId, ex.Message);
                return StatusCode(500, $"Error fetching event chat rooms: {ex.Message}");
            }
        }

        // NEW: Kiểm tra quyền truy cập chat room của event
        [HttpGet("event/{eventId}/access")]
        public async Task<ActionResult<bool>> CheckEventChatRoomAccess(string eventId)
        {
            var logger = HttpContext.RequestServices.GetRequiredService<ILogger<ChatRoomController>>();
            
            try
            {
                logger.LogInformation("[CheckEventChatRoomAccess] Checking access for eventId: {EventId}", eventId);
                
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(accountId))
                {
                    logger.LogWarning("[CheckEventChatRoomAccess] AccountId not found in JWT token");
                    return Unauthorized("AccountId not found in token");
                }

                var hasAccess = await _chatRoomService.CanAccessEventChatRoomAsync(eventId, accountId);
                
                logger.LogInformation("[CheckEventChatRoomAccess] Access check result for accountId {AccountId} to event {EventId}: {HasAccess}", 
                    accountId, eventId, hasAccess);
                
                return Ok(hasAccess);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "[CheckEventChatRoomAccess] Error checking access for event {EventId}: {Message}", eventId, ex.Message);
                return StatusCode(500, $"Error checking access: {ex.Message}");
            }
        }
    }
} 