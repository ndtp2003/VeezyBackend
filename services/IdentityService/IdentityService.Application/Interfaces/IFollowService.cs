using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;

namespace IdentityService.Application.Interfaces;

public interface IFollowService
{
    Task<ApiResponse<FollowResponseDto>> FollowEventManagerAsync(Guid followerId, Guid followingId);
    Task<ApiResponse<bool>> UnfollowEventManagerAsync(Guid followerId, Guid followingId);
    Task<ApiResponse<PaginatedResponseDto<FollowResponseDto>>> GetFollowersAsync(Guid eventManagerId, int page, int pageSize);
    Task<ApiResponse<PaginatedResponseDto<FollowResponseDto>>> GetFollowingAsync(Guid userId, int page, int pageSize);
    Task<ApiResponse<bool>> IsFollowingAsync(Guid followerId, Guid followingId);
    Task<ApiResponse<bool>> UnfollowEventAsync(Guid accoundId, Guid eventId);
    Task<ApiResponse<WishListResponseDto>> FollowEventAsync(Guid accoundId, Guid eventId);
    Task<ApiResponse<PaginatedResponseDto<WishListResponseDto>>> GetFollowingEventByUserIdAsync(Guid accountId, int page, int pageSize);
} 