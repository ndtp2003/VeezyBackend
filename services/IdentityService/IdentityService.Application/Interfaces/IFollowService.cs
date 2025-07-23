using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;

namespace IdentityService.Application.Interfaces;

public interface IFollowService
{
    // Follow EventManager methods (using userId)
    Task<ApiResponse<FollowResponseDto>> FollowEventManagerAsync(Guid followerUserId, Guid followingUserId);
    Task<ApiResponse<bool>> UnfollowEventManagerAsync(Guid followerUserId, Guid followingUserId);
    Task<ApiResponse<PaginatedResponseDto<FollowResponseDto>>> GetFollowersAsync(Guid eventManagerUserId, int page, int pageSize);
    Task<ApiResponse<PaginatedResponseDto<FollowResponseDto>>> GetFollowingAsync(Guid userId, int page, int pageSize);
    Task<ApiResponse<bool>> IsFollowingAsync(Guid followerUserId, Guid followingUserId);
    
    // Follow Event methods (using accountId for API compatibility)
    Task<ApiResponse<WishListResponseDto>> FollowEventAsync(Guid userId, Guid eventId);
    Task<ApiResponse<bool>> UnfollowEventAsync(Guid userId, Guid eventId);
    Task<ApiResponse<PaginatedResponseDto<WishListResponseDto>>> GetFollowingEventByUserIdAsync(Guid userId, int page, int pageSize);
    Task<ApiResponse<PaginatedResponseDto<WishListResponseDto>>> GetFollowersByEventAsync(Guid eventId, int page, int pageSize);
} 