using IdentityService.Application.Common;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.Extensions.Logging;
using Data.Mongo.Entities;
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Diagnostics;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;

namespace IdentityService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FollowController : ControllerBase
{
    private readonly IFollowService _followService;
    private readonly IFollowRepository _followRepository;
    private readonly ILogger<FollowController> _logger;
    private readonly IHubContext<NotificationHub> _hubContext;

    public FollowController(IFollowService followService, IFollowRepository followRepository, ILogger<FollowController> logger, IHubContext<NotificationHub> hubContext)
    {
        _followService = followService;
        _followRepository = followRepository;
        _logger = logger;
        _hubContext = hubContext;
    }

    // Helper method to convert accountId to userId
    private async Task<Guid?> GetUserIdFromAccountIdAsync(Guid accountId)
    {
        var user = await _followRepository.GetUserByAccountIdAsync(accountId);
        return user?.UserId;
    }

    [HttpPost("{followingAccountId}")]
    public async Task<ActionResult<ApiResponse<FollowResponseDto>>> FollowEventManager(Guid followingAccountId)
    {
        var followerAccountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(followerAccountId))
            return BadRequest(ApiResponse<FollowResponseDto>.Fail(400, "Invalid token: missing user id"));

        // Convert accountIds to userIds
        var followerUserId = await GetUserIdFromAccountIdAsync(Guid.Parse(followerAccountId));
        var followingUserId = await GetUserIdFromAccountIdAsync(followingAccountId);

        if (followerUserId == null || followingUserId == null)
            return BadRequest(ApiResponse<FollowResponseDto>.Fail(400, "User not found"));

        var result = await _followService.FollowEventManagerAsync(followerUserId.Value, followingUserId.Value);
        if (result.Flag)
        {
            await _hubContext.Clients.User(followingUserId.ToString()).SendAsync("UserFollowed", followerUserId);
            await _hubContext.Clients.User(followerUserId.ToString()).SendAsync("FollowedEventManager", followingUserId);
        }
        if (!result.Flag)
            return StatusCode(result.Code, result);

        return Ok(result);
    }

    [HttpDelete("{followingAccountId}")]
    public async Task<ActionResult<ApiResponse<bool>>> UnfollowEventManager(Guid followingAccountId)
    {
        try
        {
            _logger.LogInformation("Starting unfollow process for followingAccountId: {FollowingAccountId}", followingAccountId);

            var followerAccountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(followerAccountId))
            {
                _logger.LogWarning("Unfollow failed: Invalid token - missing user id");
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }

            // Convert accountIds to userIds
            var followerUserId = await GetUserIdFromAccountIdAsync(Guid.Parse(followerAccountId));
            var followingUserId = await GetUserIdFromAccountIdAsync(followingAccountId);

            if (followerUserId == null || followingUserId == null)
                return BadRequest(ApiResponse<bool>.Fail(400, "User not found"));

            _logger.LogInformation("Unfollow request from followerUserId: {FollowerUserId} to followingUserId: {FollowingUserId}", 
                followerUserId, followingUserId);

            var result = await _followService.UnfollowEventManagerAsync(followerUserId.Value, followingUserId.Value);
            
            if (result.Flag)
            {
                await _hubContext.Clients.User(followingUserId.ToString()).SendAsync("UserUnfollowed", followerUserId);
                await _hubContext.Clients.User(followerUserId.ToString()).SendAsync("UnfollowedEventManager", followingUserId);
            }

            if (!result.Flag)
            {
                _logger.LogWarning("Unfollow failed with code {Code}: {Message}", 
                    result.Code, result.Message);
                return StatusCode(result.Code, result);
            }

            _logger.LogInformation("Successfully unfollowed. FollowerUserId: {FollowerUserId}, FollowingUserId: {FollowingUserId}", 
                followerUserId, followingUserId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during unfollow process. FollowingAccountId: {FollowingAccountId}", followingAccountId);
            return StatusCode(500, ApiResponse<bool>.Fail(500, "An unexpected error occurred during unfollow process"));
        }
    }

    [HttpGet("followers")]
    [Authorize(Roles = "EventManager")]
    public async Task<ActionResult<ApiResponse<PaginatedResponseDto<FollowResponseDto>>>> GetFollowers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var eventManagerAccountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(eventManagerAccountId))
            return BadRequest(ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Fail(400, "Invalid token: missing user id"));

        // Convert accountId to userId
        var eventManagerUserId = await GetUserIdFromAccountIdAsync(Guid.Parse(eventManagerAccountId));
        if (eventManagerUserId == null)
            return BadRequest(ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Fail(400, "User not found"));

        var result = await _followService.GetFollowersAsync(eventManagerUserId.Value, page, pageSize);
        if (result.Flag)
            await _hubContext.Clients.User(eventManagerUserId.ToString()).SendAsync("FollowersFetched", result.Data);
        if (!result.Flag)
            return StatusCode(result.Code, result);

        return Ok(result);
    }

    [HttpGet("following")]
    public async Task<ActionResult<ApiResponse<PaginatedResponseDto<FollowResponseDto>>>> GetFollowing(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(accountId))
            return BadRequest(ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Fail(400, "Invalid token: missing user id"));

        // Convert accountId to userId
        var userId = await GetUserIdFromAccountIdAsync(Guid.Parse(accountId));
        if (userId == null)
            return BadRequest(ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Fail(400, "User not found"));

        var result = await _followService.GetFollowingAsync(userId.Value, page, pageSize);
        if (result.Flag)
            await _hubContext.Clients.User(userId.ToString()).SendAsync("FollowingFetched", result.Data);
        if (!result.Flag)
            return StatusCode(result.Code, result);

        return Ok(result);
    }

    [HttpGet("check/{followingAccountId}")]
    public async Task<ActionResult<ApiResponse<bool>>> IsFollowing(Guid followingAccountId)
    {
        var followerAccountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(followerAccountId))
            return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));

        // Convert accountIds to userIds
        var followerUserId = await GetUserIdFromAccountIdAsync(Guid.Parse(followerAccountId));
        var followingUserId = await GetUserIdFromAccountIdAsync(followingAccountId);

        if (followerUserId == null || followingUserId == null)
            return BadRequest(ApiResponse<bool>.Fail(400, "User not found"));

        var result = await _followService.IsFollowingAsync(followerUserId.Value, followingUserId.Value);
        if (result.Flag)
            await _hubContext.Clients.User(followerUserId.ToString()).SendAsync("IsFollowingChecked", new { followerUserId, followingUserId, isFollowing = result.Data });
        if (!result.Flag)
            return StatusCode(result.Code, result);

        return Ok(result);
    }

    [HttpGet("followingEventByUserId")]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<ApiResponse<PaginatedResponseDto<WishListResponseDto>>>> GetFollowingEventByUserId(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(accountId))
            return BadRequest(ApiResponse<PaginatedResponseDto<WishListResponseDto>>.Fail(400, "Invalid token: missing account id"));

        var result = await _followService.GetFollowingEventByUserIdAsync(Guid.Parse(accountId), page, pageSize);
        if (result.Flag)
            await _hubContext.Clients.User(accountId).SendAsync("FollowingEventFetched", result.Data);
        if (!result.Flag)
            return StatusCode(result.Code, result);

        return Ok(result);
    }

    [HttpPost("followEvent")]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<ApiResponse<WishListResponseDto>>> FollowEvent(Guid eventId)
    {
        var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(accountId))
            return BadRequest(ApiResponse<WishListResponseDto>.Fail(400, "Invalid token: missing account id"));
        var result = await _followService.FollowEventAsync(Guid.Parse(accountId), eventId);
        if (result.Flag)
            await _hubContext.Clients.User(accountId).SendAsync("EventFollowed", eventId);
        if (!result.Flag)
            return StatusCode(result.Code, result);
        return Ok(result);
    }

    [HttpDelete("unfollowEvent")]
    [Authorize(Roles = "Customer")]
    public async Task<ActionResult<ApiResponse<bool>>> UnfollowEvent(Guid eventId)
    {
        try
        {
            var accountId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(accountId))
            {
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing account id"));
            }
            var result = await _followService.UnfollowEventAsync(Guid.Parse(accountId), eventId);

            if (result.Flag)
                await _hubContext.Clients.User(accountId).SendAsync("EventUnfollowed", eventId);

            if (!result.Flag)
            {
                return StatusCode(result.Code, result);
            }
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, ex);
        }
    }
} 