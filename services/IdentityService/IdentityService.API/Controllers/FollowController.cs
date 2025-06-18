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

namespace IdentityService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FollowController : ControllerBase
{
    private readonly IFollowService _followService;
    private readonly ILogger<FollowController> _logger;

    public FollowController(IFollowService followService, ILogger<FollowController> logger)
    {
        _followService = followService;
        _logger = logger;
    }

    [HttpPost("{followingId}")]
    public async Task<ActionResult<ApiResponse<FollowResponseDto>>> FollowEventManager(Guid followingId)
    {
        var followerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(followerId))
            return BadRequest(ApiResponse<FollowResponseDto>.Fail(400, "Invalid token: missing user id"));

        var result = await _followService.FollowEventManagerAsync(Guid.Parse(followerId), followingId);
        if (!result.Flag)
            return StatusCode(result.Code, result);

        return Ok(result);
    }

    [HttpDelete("{followingId}")]
    public async Task<ActionResult<ApiResponse<bool>>> UnfollowEventManager(Guid followingId)
    {
        try
        {
            _logger.LogInformation("Starting unfollow process for followingId: {FollowingId}", followingId);

            var followerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(followerId))
            {
                _logger.LogWarning("Unfollow failed: Invalid token - missing user id");
                return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));
            }

            _logger.LogInformation("Unfollow request from followerId: {FollowerId} to followingId: {FollowingId}", 
                followerId, followingId);

            var result = await _followService.UnfollowEventManagerAsync(Guid.Parse(followerId), followingId);
            
            if (!result.Flag)
            {
                _logger.LogWarning("Unfollow failed with code {Code}: {Message}", 
                    result.Code, result.Message);
                return StatusCode(result.Code, result);
            }

            _logger.LogInformation("Successfully unfollowed. FollowerId: {FollowerId}, FollowingId: {FollowingId}", 
                followerId, followingId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during unfollow process. FollowingId: {FollowingId}", followingId);
            return StatusCode(500, ApiResponse<bool>.Fail(500, "An unexpected error occurred during unfollow process"));
        }
    }

    [HttpGet("followers")]
    [Authorize(Roles = "EventManager")]
    public async Task<ActionResult<ApiResponse<PaginatedResponseDto<FollowResponseDto>>>> GetFollowers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var eventManagerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(eventManagerId))
            return BadRequest(ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Fail(400, "Invalid token: missing user id"));

        var result = await _followService.GetFollowersAsync(Guid.Parse(eventManagerId), page, pageSize);
        if (!result.Flag)
            return StatusCode(result.Code, result);

        return Ok(result);
    }

    [HttpGet("following")]
    public async Task<ActionResult<ApiResponse<PaginatedResponseDto<FollowResponseDto>>>> GetFollowing(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
            return BadRequest(ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Fail(400, "Invalid token: missing user id"));

        var result = await _followService.GetFollowingAsync(Guid.Parse(userId), page, pageSize);
        if (!result.Flag)
            return StatusCode(result.Code, result);

        return Ok(result);
    }

    [HttpGet("check/{followingId}")]
    public async Task<ActionResult<ApiResponse<bool>>> IsFollowing(Guid followingId)
    {
        var followerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(followerId))
            return BadRequest(ApiResponse<bool>.Fail(400, "Invalid token: missing user id"));

        var result = await _followService.IsFollowingAsync(Guid.Parse(followerId), followingId);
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