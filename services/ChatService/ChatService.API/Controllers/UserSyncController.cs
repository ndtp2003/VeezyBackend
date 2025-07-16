using Microsoft.AspNetCore.Mvc;
using ChatService.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace ChatService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UserSyncController : ControllerBase
    {
        private readonly IUserSyncService _userSyncService;

        public UserSyncController(IUserSyncService userSyncService)
        {
            _userSyncService = userSyncService;
        }

        [HttpPost("sync-user/{userId}")]
        public async Task<ActionResult<bool>> SyncUser(string userId)
        {
            try
            {
                var result = await _userSyncService.SyncUserAsync(userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Internal server error", error = ex.Message });
            }
        }

        [HttpPost("sync-all-users")]
        public async Task<ActionResult<int>> SyncAllUsers()
        {
            try
            {
                var result = await _userSyncService.SyncAllUsersAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Internal server error", error = ex.Message });
            }
        }

        [HttpPost("sync-user-by-account/{accountId}")]
        public async Task<ActionResult<bool>> SyncUserByAccountId(string accountId)
        {
            try
            {
                var result = await _userSyncService.SyncUserByAccountIdAsync(accountId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Internal server error", error = ex.Message });
            }
        }

        [HttpGet("chat-user/{userId}")]
        public async Task<ActionResult<object>> GetChatUser(string userId)
        {
            try
            {
                var result = await _userSyncService.GetChatUserAsync(userId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Internal server error", error = ex.Message });
            }
        }
    }
} 