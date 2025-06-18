using Data.Mongo.Entities;
using IdentityService.Application.Common;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using SharedPref.Enums;
using SharedPref.Hubs;

namespace IdentityService.Infrastructure.Services;

public class FollowService : IFollowService
{
    private readonly IFollowRepository _followRepository;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<FollowService> _logger;

    public FollowService(
        IFollowRepository followRepository, 
        IHubContext<NotificationHub> hubContext,
        ILogger<FollowService> logger)
    {
        _followRepository = followRepository;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<ApiResponse<FollowResponseDto>> FollowEventManagerAsync(Guid followerId, Guid followingId)
    {
        try
        {
            // Check if already following
            var existingFollow = await _followRepository.GetFollowByUserIdsAsync(followerId, followingId);
            if (existingFollow != null)
            {
                if (existingFollow.IsActive)
                    return ApiResponse<FollowResponseDto>.Fail(400, "Already following this event manager");
                
                // Reactivate follow
                existingFollow.IsActive = true;
                await _followRepository.CreateFollowAsync(existingFollow);
                var followResponse = await MapToFollowResponseDto(existingFollow);
                return ApiResponse<FollowResponseDto>.Success(followResponse);
            }

            // Validate accounts
            var followerAccount = await _followRepository.GetAccountByIdAsync(followerId);
            var followingAccount = await _followRepository.GetAccountByIdAsync(followingId);

            if (followerAccount == null || followingAccount == null)
                return ApiResponse<FollowResponseDto>.Fail(404, "Account not found");

            if (followingAccount.Role != Role.EventManager)
                return ApiResponse<FollowResponseDto>.Fail(400, "Can only follow event managers");

            // Create new follow
            var follow = new Follow
            {
                FollowId = Guid.NewGuid(),
                FollowerId = followerId,
                FollowingId = followingId,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var createdFollow = await _followRepository.CreateFollowAsync(follow);
            var response = await MapToFollowResponseDto(createdFollow);

            // Send real-time notification
            await _hubContext.Clients.User(followingId.ToString())
                .SendAsync("ReceiveFollowNotification", new
                {
                    followerId = followerId,
                    followerName = response.FollowerFullName,
                    timestamp = DateTime.UtcNow
                });

            return ApiResponse<FollowResponseDto>.Success(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<FollowResponseDto>.Fail(500, "An error occurred while following the event manager");
        }
    }

    public async Task<ApiResponse<bool>> UnfollowEventManagerAsync(Guid followerId, Guid followingId)
    {
        try
        {
            _logger.LogInformation("Starting UnfollowEventManagerAsync. FollowerId: {FollowerId}, FollowingId: {FollowingId}", 
                followerId, followingId);

            var follow = await _followRepository.GetFollowByUserIdsAsync(followerId, followingId);
            if (follow == null)
            {
                _logger.LogWarning("Follow relationship not found. FollowerId: {FollowerId}, FollowingId: {FollowingId}", 
                    followerId, followingId);
                return ApiResponse<bool>.Fail(404, "Follow relationship not found");
            }

            _logger.LogInformation("Found follow relationship. FollowId: {FollowId}, IsActive: {IsActive}", 
                follow.FollowId, follow.IsActive);

            follow.IsActive = false;
            await _followRepository.CreateFollowAsync(follow);
            _logger.LogInformation("Successfully deactivated follow relationship. FollowId: {FollowId}", follow.FollowId);

            try
            {
                // Send real-time notification
                await _hubContext.Clients.User(followingId.ToString())
                    .SendAsync("ReceiveUnfollowNotification", new
                    {
                        followerId = followerId,
                        timestamp = DateTime.UtcNow
                    });
                _logger.LogInformation("Successfully sent unfollow notification to user: {FollowingId}", followingId);
            }
            catch (Exception ex)
            {
                // Log but don't fail the request if notification fails
                _logger.LogError(ex, "Failed to send unfollow notification to user: {FollowingId}", followingId);
            }

            return ApiResponse<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UnfollowEventManagerAsync. FollowerId: {FollowerId}, FollowingId: {FollowingId}", 
                followerId, followingId);
            return ApiResponse<bool>.Fail(500, "An error occurred while unfollowing the event manager");
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<FollowResponseDto>>> GetFollowersAsync(Guid eventManagerId, int page, int pageSize)
    {
        try
        {
            var followers = await _followRepository.GetFollowersByEventManagerIdAsync(eventManagerId);
            var followerDtos = new List<FollowResponseDto>();

            foreach (var follow in followers)
            {
                var dto = await MapToFollowResponseDto(follow);
                followerDtos.Add(dto);
            }

            var paginatedFollowers = PaginateResults(followerDtos, page, pageSize);
            return ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Success(paginatedFollowers);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Fail(500, "An error occurred while retrieving followers");
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<FollowResponseDto>>> GetFollowingAsync(Guid userId, int page, int pageSize)
    {
        try
        {
            var following = await _followRepository.GetFollowingByUserIdAsync(userId);
            var followingDtos = new List<FollowResponseDto>();

            foreach (var follow in following)
            {
                var dto = await MapToFollowResponseDto(follow);
                followingDtos.Add(dto);
            }

            var paginatedFollowing = PaginateResults(followingDtos, page, pageSize);
            return ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Success(paginatedFollowing);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<FollowResponseDto>>.Fail(500, "An error occurred while retrieving following list");
        }
    }

    public async Task<ApiResponse<bool>> IsFollowingAsync(Guid followerId, Guid followingId)
    {
        try
        {
            var isFollowing = await _followRepository.IsFollowingAsync(followerId, followingId);
            return ApiResponse<bool>.Success(isFollowing);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail(500, "An error occurred while checking follow status");
        }
    }

    private async Task<FollowResponseDto> MapToFollowResponseDto(Follow follow)
    {
        var followerAccount = await _followRepository.GetAccountByIdAsync(follow.FollowerId);
        var followingAccount = await _followRepository.GetAccountByIdAsync(follow.FollowingId);
        var followerUser = await _followRepository.GetUserByAccountIdAsync(follow.FollowerId);
        var followingUser = await _followRepository.GetUserByAccountIdAsync(follow.FollowingId);

        if (followerAccount == null || followingAccount == null || followerUser == null || followingUser == null)
            throw new Exception("Account or user not found");

        return new FollowResponseDto
        {
            FollowId = follow.FollowId,
            FollowerId = follow.FollowerId,
            FollowerUsername = followerAccount.Username,
            FollowerFullName = followerUser.FullName,
            FollowerAvatar = null,
            FollowingId = follow.FollowingId,
            FollowingUsername = followingAccount.Username,
            FollowingFullName = followingUser.FullName,
            FollowingAvatar = null,
            FollowingRole = followingAccount.Role,
            CreatedAt = follow.CreatedAt,
            IsActive = follow.IsActive
        };
    }

    private async Task<WishListResponseDto> MapToFollowEventResponseDto(WishList wishList)
    {
        return new WishListResponseDto
        {
            WishListId = wishList.WishListId,
            UserId = wishList.UserId,
            EventId = wishList.EventId,
            CreatedAt = wishList.CreateAt
        };
    }

    private PaginatedResponseDto<T> PaginateResults<T>(List<T> items, int page, int pageSize)
    {
        var totalItems = items.Count;
        var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
        var currentPage = Math.Max(1, Math.Min(page, totalPages));
        var startIndex = (currentPage - 1) * pageSize;
        var pagedItems = items.Skip(startIndex).Take(pageSize).ToList();

        return new PaginatedResponseDto<T>
        {
            Items = pagedItems,
            TotalItems = totalItems,
            TotalPages = totalPages,
            CurrentPage = currentPage
        };
    }

    public async Task<ApiResponse<WishListResponseDto>> FollowEventAsync(Guid accountId, Guid eventId)
    {
        try
        {       
            // Validate accounts
            var user = await _followRepository.GetUserByAccountIdAsync(accountId);
            if (user == null)
            {
                return ApiResponse<WishListResponseDto>.Fail(404, "User not found");
            }
            var followingEvent = await _followRepository.GetEventByIdAsync(eventId);
            if (followingEvent == null)
            {
                return ApiResponse<WishListResponseDto>.Fail(404, "Event not found");
            }
            var existingFollow = await _followRepository.GetFollowByUserAndEventIdsAsync(accountId, eventId);
            if (existingFollow != null)
            {
                return ApiResponse<WishListResponseDto>.Fail(400, "Already following this event");
            }

            var follow = new WishList
            {
                WishListId = Guid.NewGuid(),
                UserId = user.UserId,
                EventId = eventId,
                CreateAt = DateTime.UtcNow
            };

            var createdFollow = await _followRepository.CreateFollowEventAsync(follow);
            var response = await MapToFollowEventResponseDto(createdFollow);

            // Send real-time notification
            await _hubContext.Clients.User(accountId.ToString())
                .SendAsync("ReceiveFollowNotification", new
                {
                    followerId = accountId,
                    timestamp = DateTime.UtcNow
                });

            return ApiResponse<WishListResponseDto>.Success(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<WishListResponseDto>.Fail(500, "An error occurred while following the event");
        }
    }

    public async Task<ApiResponse<bool>> UnfollowEventAsync(Guid accountId, Guid eventId)
    {
        var user = await _followRepository.GetUserByAccountIdAsync(accountId);
        if (user == null)
        {
            return ApiResponse<bool>.Fail(404, "User not found");
        }
        var followingEvent = await _followRepository.GetEventByIdAsync(eventId);
        if (followingEvent == null)
        {
            return ApiResponse<bool>.Fail(404, "Event not found");
        }
        var existingFollow = await _followRepository.GetFollowByUserAndEventIdsAsync(accountId, eventId);
        if (existingFollow == null)
        {
            return ApiResponse<bool>.Fail(404, "Follow relationship not found");
        }
        try
        {
            var unfollow = await _followRepository.UnfollowEventAsync(existingFollow.WishListId);
            try
            {
                // Send real-time notification
                await _hubContext.Clients.User(accountId.ToString())
                    .SendAsync("ReceiveUnfollowNotification", new
                    {
                        followerId = accountId,
                        timestamp = DateTime.UtcNow
                    });
            }
            catch (Exception ex)
            {
                // Log but don't fail the request if notification fails
                _logger.LogError(ex, "Failed to send unfollow notification to user: {accountId}", accountId);
            }
            return ApiResponse<bool>.Success(true);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail(500, "An error occurred while unfollowing the event");
        }
    }
    public async Task<ApiResponse<PaginatedResponseDto<WishListResponseDto>>> GetFollowingEventByUserIdAsync(Guid accountId, int page, int pageSize)
    {
        try
        {
            var user = await _followRepository.GetUserByAccountIdAsync(accountId);
            if (user == null)
            {
                return ApiResponse<PaginatedResponseDto<WishListResponseDto>>.Fail(404, "User not found");
            }
            var following = await _followRepository.GetFollowingEventByUserIdAsync(user.UserId);
            var followingDtos = new List<WishListResponseDto>();

            foreach (var follow in following)
            {
                var dto = await MapToFollowEventResponseDto(follow);
                followingDtos.Add(dto);
            }

            var paginatedFollowing = PaginateResults(followingDtos, page, pageSize);
            return ApiResponse<PaginatedResponseDto<WishListResponseDto>>.Success(paginatedFollowing);
        }
        catch (Exception ex)
        {
            return ApiResponse<PaginatedResponseDto<WishListResponseDto>>.Fail(500, "An error occurred while retrieving following list");
        }
    }
} 