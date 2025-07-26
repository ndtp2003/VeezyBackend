using Microsoft.AspNetCore.Mvc;
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using ChatService.Domain.Entities;
using ChatService.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ChatService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly IChatRoomService _chatRoomService;
        private readonly IUserSyncService _userSyncService;

        public AdminController(IChatRoomService chatRoomService, IUserSyncService userSyncService)
        {
            _chatRoomService = chatRoomService;
            _userSyncService = userSyncService;
        }

        // Lấy tất cả chat rooms cho admin (support requests, etc.)
        [HttpGet("rooms")]
        public async Task<ActionResult<List<ChatRoomResponseDto>>> GetAdminChatRooms()
        {
            try
            {
                // Get current admin userId from JWT token
                var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                string? currentUserId = null;
                
                if (!string.IsNullOrEmpty(accountId))
                {
                    var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                    currentUserId = chatUser?.UserId;
                }
                
                // Lấy tất cả rooms với unread count cho admin hiện tại
                var result = await _chatRoomService.GetAllChatRoomsAsync(currentUserId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error fetching admin chat rooms: {ex.Message}");
            }
        }

        // Lấy danh sách users online (admin only)
        [HttpGet("online-users")]
        public async Task<ActionResult<List<ChatUser>>> GetOnlineUsers()
        {
            try
            {
                // Lấy tất cả users với trạng thái online
                var result = await _userSyncService.GetOnlineUsersForAdminAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error fetching online users: {ex.Message}");
            }
        }

        // Lấy thống kê chat cho admin
        [HttpGet("statistics")]
        public async Task<ActionResult<object>> GetChatStatistics()
        {
            try
            {
                var stats = new
                {
                    TotalRooms = await _chatRoomService.GetTotalRoomsCountAsync(),
                    ActiveRooms = await _chatRoomService.GetActiveRoomsCountAsync(),
                    TotalUsers = await _userSyncService.GetTotalUsersCountAsync(),
                    OnlineUsers = await _userSyncService.GetOnlineUsersCountAsync()
                };
                return Ok(stats);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error fetching chat statistics: {ex.Message}");
            }
        }

        // Xóa chat room (admin only)
        [HttpDelete("rooms/{roomId}")]
        public async Task<ActionResult> DeleteChatRoom(string roomId)
        {
            try
            {
                // Get admin user ID from claims
                var adminUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "admin";
                
                var result = await _chatRoomService.DeleteChatRoomAsync(roomId, adminUserId);
                if (result)
                {
                    return Ok(new { message = "Chat room deleted successfully" });
                }
                return NotFound("Chat room not found");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error deleting chat room: {ex.Message}");
            }
        }

        // Lấy user theo ID (admin only)
        [HttpGet("users/{userId}")]
        public async Task<ActionResult<UserDto>> GetUserById(string userId)
        {
            try
            {
                var result = await _userSyncService.GetUserByIdAsync(userId);
                if (result == null)
                {
                    return NotFound("User not found");
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error fetching user: {ex.Message}");
            }
        }
    }
}
