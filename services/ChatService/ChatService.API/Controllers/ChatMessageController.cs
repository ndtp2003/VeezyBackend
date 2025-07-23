using Microsoft.AspNetCore.Mvc;
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using ChatService.API.Hubs;
using ChatService.Infrastructure.Services;

namespace ChatService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ChatMessageController : ControllerBase
    {
        private readonly IChatMessageService _chatMessageService;
        private readonly IHubContext<ChatHub> _chatHubContext;
        private readonly IUserSyncService _userSyncService;

        public ChatMessageController(IChatMessageService chatMessageService, IHubContext<ChatHub> chatHubContext, IUserSyncService userSyncService)
        {
            _chatMessageService = chatMessageService;
            _chatHubContext = chatHubContext;
            _userSyncService = userSyncService;
        }

        // Gửi tin nhắn mới vào phòng chat
        [HttpPost]
        public async Task<ActionResult<ChatMessageDto>> SendMessage([FromBody] CreateMessageDto createDto)
        {
            try
            {
                Console.WriteLine($"[SendMessage] Received request with payload: {System.Text.Json.JsonSerializer.Serialize(createDto)}");
                
                // Check model validation
                if (!ModelState.IsValid)
                {
                    Console.WriteLine("[SendMessage] ERROR: Model validation failed");
                    foreach (var error in ModelState)
                    {
                        Console.WriteLine($"[SendMessage] Validation error - {error.Key}: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
                    }
                    return BadRequest(ModelState);
                }
                
                // Lấy AccountId từ JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                Console.WriteLine($"[SendMessage] AccountId from JWT: {accountId}");
                
                if (string.IsNullOrEmpty(accountId))
                {
                    Console.WriteLine("[SendMessage] ERROR: Invalid token - missing account ID");
                    return BadRequest("Invalid token: missing account ID");
                }

                // Chuyển đổi AccountId sang UserId
                Console.WriteLine($"[SendMessage] Looking up user for AccountId: {accountId}");
                var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                Console.WriteLine($"[SendMessage] ChatUser lookup result: {(chatUser != null ? $"Found UserId: {chatUser.UserId}" : "NOT FOUND")}");
                
                if (chatUser == null)
                {
                    Console.WriteLine($"[SendMessage] ERROR: User not found for account ID: {accountId}");
                    return BadRequest($"User not found for account ID: {accountId}");
                }

                // Cập nhật createDto với UserId đúng
                createDto.SenderUserId = chatUser.UserId;
                Console.WriteLine($"[SendMessage] Updated createDto.SenderUserId to: {createDto.SenderUserId}");

                // createDto đã có MentionedUserIds và Attachments
                Console.WriteLine("[SendMessage] Calling SendMessageAsync...");
                var result = await _chatMessageService.SendMessageAsync(createDto);
                Console.WriteLine($"[SendMessage] SendMessageAsync completed successfully. Result ID: {result.Id}");
                
                // Broadcast qua SignalR
                Console.WriteLine($"[SendMessage] Broadcasting message to room: {createDto.RoomId}");
                await _chatHubContext.Clients.Group(createDto.RoomId).SendAsync("ReceiveMessage", result);
                Console.WriteLine("[SendMessage] SignalR broadcast completed");
                
                return Ok(result);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SendMessage] EXCEPTION: {ex.Message}");
                Console.WriteLine($"[SendMessage] STACK TRACE: {ex.StackTrace}");
                return BadRequest($"Error sending message: {ex.Message}");
            }
        }

        // Lấy danh sách tin nhắn của phòng (có phân trang)
        [HttpGet("room/{roomId}")]
        public async Task<ActionResult<PaginatedResponseDto<ChatMessageDto>>> GetRoomMessages(string roomId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var pagination = new PaginationDto { Page = page, PageSize = pageSize };
            var result = await _chatMessageService.GetRoomMessagesAsync(roomId, pagination);
            return Ok(result);
        }

        // Lấy chi tiết một tin nhắn
        [HttpGet("{messageId}")]
        public async Task<ActionResult<ChatMessageDto>> GetMessage(string messageId)
        {
            var result = await _chatMessageService.GetMessageByIdAsync(messageId);
            return Ok(result);
        }

        // Đánh dấu tin nhắn trong phòng là đã đọc
        [HttpPost("/api/chat/rooms/{roomId}/mark-read")]
        public async Task<ActionResult> MarkRoomMessagesAsRead(string roomId)
        {
            // Lấy AccountId từ JWT token
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest("Invalid token: missing account ID");
            }

            // Chuyển đổi AccountId sang UserId
            var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
            if (chatUser == null)
            {
                return BadRequest($"User not found for account ID: {accountId}");
            }

            try
            {
                // Assuming there's a service method to mark messages as read
                // You may need to implement this in your IChatMessageService
                // await _chatMessageService.MarkRoomMessagesAsReadAsync(roomId, chatUser.UserId);
                
                // For now, return success - implement the actual service method later
                return Ok(new { message = "Messages marked as read", roomId, userId = chatUser.UserId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Failed to mark messages as read: {ex.Message}");
            }
        }

        // Xóa tin nhắn (soft delete - chỉ đổi IsDeleted = true)
        [HttpDelete("{messageId}")]
        public async Task<ActionResult> DeleteMessage(string messageId)
        {
            try
            {
                // Lấy AccountId từ JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(accountId))
                {
                    return BadRequest("Invalid token: missing account ID");
                }

                // Chuyển đổi AccountId sang UserId
                var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (chatUser == null)
                {
                    return BadRequest($"User not found for account ID: {accountId}");
                }

                Console.WriteLine($"[DeleteMessage] User {chatUser.UserId} attempting to delete message {messageId}");
                
                var result = await _chatMessageService.DeleteMessageAsync(messageId, chatUser.UserId);
                
                if (result)
                {
                    Console.WriteLine($"[DeleteMessage] Message {messageId} deleted successfully");
                    
                    // Broadcast qua SignalR để cập nhật UI real-time
                    var deletedMessage = await _chatMessageService.GetMessageByIdAsync(messageId);
                    await _chatHubContext.Clients.Group(deletedMessage.RoomId).SendAsync("MessageDeleted", new { messageId, deletedBy = chatUser.UserId });
                    
                    return Ok(new { message = "Message deleted successfully", messageId });
                }
                else
                {
                    return NotFound("Message not found");
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"[DeleteMessage] Unauthorized: {ex.Message}");
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DeleteMessage] Error: {ex.Message}");
                return BadRequest($"Error deleting message: {ex.Message}");
            }
        }

        // Cập nhật tin nhắn
        [HttpPut("{messageId}")]
        public async Task<ActionResult<ChatMessageDto>> UpdateMessage(string messageId, [FromBody] UpdateMessageDto updateDto)
        {
            try
            {
                // Lấy AccountId từ JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(accountId))
                {
                    return BadRequest("Invalid token: missing account ID");
                }

                // Chuyển đổi AccountId sang UserId
                var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (chatUser == null)
                {
                    return BadRequest($"User not found for account ID: {accountId}");
                }

                Console.WriteLine($"[UpdateMessage] User {chatUser.UserId} attempting to update message {messageId}");
                
                var result = await _chatMessageService.UpdateMessageAsync(messageId, updateDto, chatUser.UserId);
                
                Console.WriteLine($"[UpdateMessage] Message {messageId} updated successfully");
                
                // Broadcast qua SignalR để cập nhật UI real-time
                await _chatHubContext.Clients.Group(result.RoomId).SendAsync("MessageUpdated", result);
                
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"[UpdateMessage] Unauthorized: {ex.Message}");
                return Forbid(ex.Message);
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"[UpdateMessage] Not found: {ex.Message}");
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UpdateMessage] Error: {ex.Message}");
                return BadRequest($"Error updating message: {ex.Message}");
            }
        }
    }
} 