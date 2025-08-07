using ChatService.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ChatService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatUsersController : ControllerBase
    {
        private readonly IUserSyncService _userSyncService;
        private readonly ILogger<ChatUsersController> _logger;

        public ChatUsersController(IUserSyncService userSyncService, ILogger<ChatUsersController> logger)
        {
            _userSyncService = userSyncService;
            _logger = logger;
        }

        /// <summary>
        /// Update online status của user trong ChatUsers collection
        /// Được gọi từ IdentityService khi status thay đổi
        /// </summary>
        [HttpPut("update-online-status/{accountId}")]
        public async Task<IActionResult> UpdateOnlineStatus(string accountId, [FromBody] UpdateOnlineStatusRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(accountId))
                {
                    return BadRequest("AccountId is required");
                }

                var result = await _userSyncService.UpdateUserOnlineStatusAsync(accountId, request.IsOnline);
                
                if (result)
                {
                    _logger.LogDebug("Successfully updated online status for account {AccountId} to {IsOnline}", accountId, request.IsOnline);
                    return Ok(new { Success = true, Message = "Online status updated successfully" });
                }
                else
                {
                    _logger.LogWarning("Failed to update online status for account {AccountId} - user not found", accountId);
                    return NotFound(new { Success = false, Message = "User not found" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating online status for account {AccountId}", accountId);
                return StatusCode(500, new { Success = false, Message = "Internal server error" });
            }
        }
    }

    public class UpdateOnlineStatusRequest
    {
        public bool IsOnline { get; set; }
    }
}
