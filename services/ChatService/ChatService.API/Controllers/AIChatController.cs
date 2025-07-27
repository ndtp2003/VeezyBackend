using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using ChatService.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using System.Security.Claims;

namespace ChatService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AIChatController : ControllerBase
    {
        private readonly IChatRoomService _chatRoomService;
        private readonly IChatMessageService _chatMessageService;
        private readonly IAIService _aiService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public AIChatController(
            IChatRoomService chatRoomService,
            IChatMessageService chatMessageService,
            IAIService aiService,
            IHubContext<NotificationHub> hubContext)
        {
            _chatRoomService = chatRoomService;
            _chatMessageService = chatMessageService;
            _aiService = aiService;
            _hubContext = hubContext;
        }

        [HttpPost("create-room")]
        public async Task<ActionResult<ChatRoomResponseDto>> CreateAIChatRoom()
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized("User ID not found in token");

                var aiRoom = await _chatRoomService.CreateOrGetAIChatRoomAsync(userId);
                return Ok(aiRoom);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error creating AI chat room: {ex.Message}");
            }
        }

        [HttpPost("send-message")]
        public async Task<ActionResult<ChatMessageDto>> SendAIMessage([FromBody] AIChatRequestDto request)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized("User ID not found in token");

                // Lấy hoặc tạo AI chat room
                var aiRoom = await _chatRoomService.CreateOrGetAIChatRoomAsync(userId);

                // Lưu user message
                var userMessage = await _chatMessageService.SendMessageAsync(new CreateMessageDto
                {
                    RoomId = aiRoom.Id,
                    SenderUserId = userId,
                    Content = request.Question,
                    Type = (int)MessageType.Text
                });

                // Sync user message sang admin room
                await _chatRoomService.SyncMessageToAdminRoomAsync(aiRoom.Id, request.Question, userId, false);

                // Gửi realtime notification cho user message
                await _hubContext.Clients.Group($"Room_{aiRoom.Id}")
                    .SendAsync("ReceiveMessage", userMessage);

                // Process AI response
                var aiResponse = await _aiService.ProcessChatRequestAsync(request.Question, request.EventId);
                
                if (aiResponse != null)
                {
                    // Lưu AI response
                    var aiMessage = await _chatMessageService.SendMessageAsync(new CreateMessageDto
                    {
                        RoomId = aiRoom.Id,
                        SenderUserId = "ai-assistant", // Special user ID for AI
                        Content = aiResponse.Answer,
                        Type = (int)MessageType.Text
                    });

                    // Sync AI response sang admin room
                    await _chatRoomService.SyncMessageToAdminRoomAsync(aiRoom.Id, aiResponse.Answer, "ai-assistant", true);

                    // Gửi realtime notification cho AI response
                    await _hubContext.Clients.Group($"Room_{aiRoom.Id}")
                        .SendAsync("ReceiveMessage", aiMessage);

                    return Ok(aiMessage);
                }

                return BadRequest("AI service unavailable");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error processing AI chat: {ex.Message}");
            }
        }

        [HttpPost("transfer-to-admin/{roomId}")]
        public async Task<ActionResult<ChatRoomResponseDto>> TransferToAdmin(string roomId)
        {
            try
            {
                var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized("User ID not found in token");

                var adminRoom = await _chatRoomService.TransferAIToAdminAsync(roomId, userId);

                // Notify user about transfer
                await _hubContext.Clients.User(userId)
                    .SendAsync("ChatTransferredToAdmin", new { 
                        aiRoomId = roomId, 
                        adminRoomId = adminRoom.Id,
                        message = "Your conversation has been transferred to admin support."
                    });

                // Notify admins about new transfer
                var adminRoom_data = await _chatRoomService.GetChatRoomByIdAsync(adminRoom.Id);
                foreach (var participant in adminRoom_data.Participants)
                {
                    if (participant.Role == "admin")
                    {
                        await _hubContext.Clients.User(participant.UserId)
                            .SendAsync("NewAdminTransfer", new {
                                roomId = adminRoom.Id,
                                userId = userId,
                                message = "A user has transferred their AI chat to admin support."
                            });
                    }
                }

                return Ok(adminRoom);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error transferring to admin: {ex.Message}");
            }
        }

        [HttpGet("admin-room/{aiRoomId}")]
        public async Task<ActionResult<ChatRoomResponseDto>> GetLinkedAdminRoom(string aiRoomId)
        {
            try
            {
                var adminRoom = await _chatRoomService.GetLinkedAdminRoomAsync(aiRoomId);
                if (adminRoom == null)
                    return NotFound("No linked admin room found");

                return Ok(adminRoom);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error getting linked admin room: {ex.Message}");
            }
        }

        [HttpGet("simple-chat")]
        [AllowAnonymous] // Cho phép frontend gọi mà không cần auth
        public async Task<ActionResult<AIChatResponseDto>> SimpleAIChat([FromQuery] string question, [FromQuery] string? eventId = null)
        {
            try
            {
                var response = await _aiService.ProcessChatRequestAsync(question, eventId);
                if (response == null)
                    return BadRequest("AI service unavailable");

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error processing simple AI chat: {ex.Message}");
            }
        }
    }
}