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

    public async Task<ApiResponse<FollowResponseDto>> FollowEventManagerAsync(Guid followerUserId, Guid followingUserId)
    {
        try
        {
            // Check if already following
            var existingFollow = await _followRepository.GetFollowByUserIdsAsync(followerUserId, followingUserId);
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

            // Validate users exist
            var followerUser = await _followRepository.GetUserByUserIdAsync(followerUserId);
            var followingUser = await _followRepository.GetUserByUserIdAsync(followingUserId);

            if (followerUser == null || followingUser == null)
                return ApiResponse<FollowResponseDto>.Fail(404, "User not found");

            // Validate following user is an event manager
            var followingAccount = await _followRepository.GetUserByAccountIdAsync(Guid.Parse(followingUser.AccountId));
            if (followingAccount == null)
                return ApiResponse<FollowResponseDto>.Fail(404, "Account not found");

            var followingAccountDetails = await _followRepository.GetAccountByIdAsync(Guid.Parse(followingUser.AccountId));
            if (followingAccountDetails?.Role != Role.EventManager)
                return ApiResponse<FollowResponseDto>.Fail(400, "Can only follow event managers");

            // Create new follow
            var follow = new Follow
            {
                FollowId = Guid.NewGuid(),
                FollowerId = followerUserId,
                FollowingId = followingUserId,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var createdFollow = await _followRepository.CreateFollowAsync(follow);
            var response = await MapToFollowResponseDto(createdFollow);

            // Send real-time notification (use accountId for SignalR)
            await _hubContext.Clients.User(followingUser.AccountId)
                .SendAsync("ReceiveFollowNotification", new
                {
                    followerId = followerUser.AccountId,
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

    public async Task<ApiResponse<bool>> UnfollowEventManagerAsync(Guid followerUserId, Guid followingUserId)
    {
        try
        {
            _logger.LogInformation("Starting UnfollowEventManagerAsync. FollowerUserId: {FollowerUserId}, FollowingUserId: {FollowingUserId}", 
                followerUserId, followingUserId);

            var follow = await _followRepository.GetFollowByUserIdsAsync(followerUserId, followingUserId);
            if (follow == null)
            {
                _logger.LogWarning("Follow relationship not found. FollowerUserId: {FollowerUserId}, FollowingUserId: {FollowingUserId}", 
                    followerUserId, followingUserId);
                return ApiResponse<bool>.Fail(404, "Follow relationship not found");
            }

            _logger.LogInformation("Found follow relationship. FollowId: {FollowId}, IsActive: {IsActive}", 
                follow.FollowId, follow.IsActive);

            follow.IsActive = false;
            await _followRepository.CreateFollowAsync(follow);
            _logger.LogInformation("Successfully deactivated follow relationship. FollowId: {FollowId}", follow.FollowId);

            try
            {
                // Get following user for SignalR notification
                var followingUser = await _followRepository.GetUserByUserIdAsync(followingUserId);
                if (followingUser != null)
                {
                    // Send real-time notification (use accountId for SignalR)
                    await _hubContext.Clients.User(followingUser.AccountId)
                        .SendAsync("ReceiveUnfollowNotification", new
                        {
                            followerId = followerUserId,
                            timestamp = DateTime.UtcNow
                        });
                    _logger.LogInformation("Successfully sent unfollow notification to user: {FollowingUserId}", followingUserId);
                }
            }
            catch (Exception ex)
            {
                // Log but don't fail the request if notification fails
                _logger.LogError(ex, "Failed to send unfollow notification to user: {FollowingUserId}", followingUserId);
            }

            return ApiResponse<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in UnfollowEventManagerAsync. FollowerUserId: {FollowerUserId}, FollowingUserId: {FollowingUserId}", 
                followerUserId, followingUserId);
            return ApiResponse<bool>.Fail(500, "An error occurred while unfollowing the event manager");
        }
    }

    public async Task<ApiResponse<PaginatedResponseDto<FollowResponseDto>>> GetFollowersAsync(Guid eventManagerUserId, int page, int pageSize)
    {
        try
        {
            var followers = await _followRepository.GetFollowersByEventManagerUserIdAsync(eventManagerUserId);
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

    public async Task<ApiResponse<bool>> IsFollowingAsync(Guid followerUserId, Guid followingUserId)
    {
        try
        {
            var isFollowing = await _followRepository.IsFollowingAsync(followerUserId, followingUserId);
            return ApiResponse<bool>.Success(isFollowing);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail(500, "An error occurred while checking follow status");
        }
    }

    private async Task<FollowResponseDto> MapToFollowResponseDto(Follow follow)
    {
        var followerUser = await _followRepository.GetUserByUserIdAsync(follow.FollowerId);
        var followingUser = await _followRepository.GetUserByUserIdAsync(follow.FollowingId);

        if (followerUser == null || followingUser == null)
            throw new Exception("User not found");

        var followerAccount = await _followRepository.GetAccountByIdAsync(Guid.Parse(followerUser.AccountId));
        var followingAccount = await _followRepository.GetAccountByIdAsync(Guid.Parse(followingUser.AccountId));

        if (followerAccount == null || followingAccount == null)
            throw new Exception("Account not found");

        return new FollowResponseDto
        {
            FollowId = follow.FollowId,
            FollowerId = follow.FollowerId,
            FollowerUsername = followerAccount.Username,
            FollowerFullName = followerUser.FullName,
            FollowerAvatar = followerUser.AvatarUrl,
            FollowingId = follow.FollowingId,
            FollowingUsername = followingAccount.Username,
            FollowingFullName = followingUser.FullName,
            FollowingAvatar = followingUser.AvatarUrl,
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

    private async Task<WishListResponseDto> MapToFollowEventAndUserResponseDto(WishList wishList, string userFullName, string eventName)
    {
        return new WishListResponseDto
        {
            WishListId = wishList.WishListId,
            UserId = wishList.UserId,
            UserName = userFullName ?? "Unknown User",
            EventId = wishList.EventId,
            EventName = eventName ?? "Unknown Event",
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

    public async Task<ApiResponse<WishListResponseDto>> FollowEventAsync(Guid userId, Guid eventId)
    {
        try
        {       
            // Get user by accountId
            //var user = await _followRepository.GetUserByAccountIdAsync(accountId);
            //if (user == null)
            //{
            //    return ApiResponse<WishListResponseDto>.Fail(404, "User not found");
            //}
            
            var followingEvent = await _followRepository.GetEventByIdAsync(eventId);
            if (followingEvent == null)
            {
                return ApiResponse<WishListResponseDto>.Fail(404, "Event not found");
            }
            
            // Check existing follow using userId (not accountId!)
            var existingFollow = await _followRepository.GetFollowByUserAndEventIdsAsync(userId, eventId);
            if (existingFollow != null)
            {
                return ApiResponse<WishListResponseDto>.Fail(400, "Already following this event");
            }

            var follow = new WishList
            {
                WishListId = Guid.NewGuid(),
                UserId = userId,
                EventId = eventId,
                CreateAt = DateTime.UtcNow
            };

            var createdFollow = await _followRepository.CreateFollowEventAsync(follow);
            var response = await MapToFollowEventResponseDto(createdFollow);

            // Send real-time notification (use accountId for SignalR)
            await _hubContext.Clients.User(userId.ToString())
                .SendAsync("ReceiveFollowNotification", new
                {
                    followerId = userId,
                    timestamp = DateTime.UtcNow
                });

            return ApiResponse<WishListResponseDto>.Success(response);
        }
        catch (Exception ex)
        {
            return ApiResponse<WishListResponseDto>.Fail(500, "An error occurred while following the event");
        }
    }

    public async Task<ApiResponse<bool>> UnfollowEventAsync(Guid userId, Guid eventId)
    {
        try
        {
            //var user = await _followRepository.GetUserByAccountIdAsync(userId);
            //if (user == null)
            //{
            //    return ApiResponse<bool>.Fail(404, "User not found");
            //}
            
            var followingEvent = await _followRepository.GetEventByIdAsync(eventId);
            if (followingEvent == null)
            {
                return ApiResponse<bool>.Fail(404, "Event not found");
            }
            
            // Check existing follow using userId (not accountId!)
            var existingFollow = await _followRepository.GetFollowByUserAndEventIdsAsync(userId, eventId);
            if (existingFollow == null)
            {
                return ApiResponse<bool>.Fail(404, "Follow relationship not found");
            }
            
            var unfollow = await _followRepository.UnfollowEventAsync(existingFollow.WishListId);
            
            try
            {
                // Send real-time notification (use accountId for SignalR)
                await _hubContext.Clients.User(userId.ToString())
                    .SendAsync("ReceiveUnfollowNotification", new
                    {
                        followerId = userId,
                        timestamp = DateTime.UtcNow
                    });
            }
            catch (Exception ex)
            {
                // Log but don't fail the request if notification fails
                _logger.LogError(ex, "Failed to send unfollow notification to user: {userId}", userId);
            }
            return ApiResponse<bool>.Success(true);
        }
        catch (Exception ex)
        {
            return ApiResponse<bool>.Fail(500, "An error occurred while unfollowing the event");
        }
    }
    public async Task<ApiResponse<PaginatedResponseDto<WishListResponseDto>>> GetFollowingEventByUserIdAsync(Guid userId, int page, int pageSize)
    {
        try
        {
            var user = await _followRepository.GetUserByUserIdAsync(userId);
            string userFullName = user.FullName;
            if (user == null)
            {
                return ApiResponse<PaginatedResponseDto<WishListResponseDto>>.Fail(404, "User not found");
            }
            var following = await _followRepository.GetFollowingEventByUserIdAsync(userId);
            var followingDtos = new List<WishListResponseDto>();

            foreach (var follow in following)
            {
                var eventDetail = await _followRepository.GetEventByIdAsync(follow.EventId);
                string eventName = eventDetail.EventName;
                var dto = await MapToFollowEventAndUserResponseDto(follow, userFullName,  eventName);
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
    public async Task<ApiResponse<PaginatedResponseDto<WishListResponseDto>>> GetFollowersByEventAsync(Guid eventId, int page, int pageSize)
    {
        try
        {
            var followers = await _followRepository.GetFollowersByEventAsync(eventId);
            var followingDtos = new List<WishListResponseDto>();
            var eventDetails = await _followRepository.GetEventByIdAsync(eventId);
            if (eventDetails == null)
            {
                return ApiResponse<PaginatedResponseDto<WishListResponseDto>>.Fail(404, "Event not found");
            }
            var eventName = eventDetails.EventName;
            foreach (var follow in followers)
            {
                var user = await _followRepository.GetUserByUserIdAsync(follow.UserId);
                if (user == null)
                {
                    _logger.LogWarning("User not found for UserId: {UserId}", follow.UserId);
                    continue; // Skip if user not found
                }
                var dto = await MapToFollowEventAndUserResponseDto(follow, user.FullName, eventName);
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