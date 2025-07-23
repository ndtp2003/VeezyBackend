using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Responses;
using Microsoft.Extensions.Logging;

namespace IdentityService.Application.Interfaces;

public interface IFollowRepository
{
    // Follow EventManager methods (using userId)
    Task<Follow> CreateFollowAsync(Follow follow);
    Task<bool> DeleteFollowAsync(Guid followId);
    Task<Follow?> GetFollowByIdAsync(Guid followId);
    Task<Follow?> GetFollowByUserIdsAsync(Guid followerUserId, Guid followingUserId);
    Task<List<Follow>> GetFollowersByEventManagerUserIdAsync(Guid eventManagerUserId);
    Task<List<Follow>> GetFollowingByUserIdAsync(Guid userId);
    Task<bool> IsFollowingAsync(Guid followerUserId, Guid followingUserId);
    
    // Helper methods for User/Account lookup
    Task<Account?> GetAccountByIdAsync(Guid accountId);
    Task<User?> GetUserByAccountIdAsync(Guid accountId);
    Task<User?> GetUserByUserIdAsync(Guid userId);
    
    // Follow Event methods (using accountId -> userId conversion)
    Task<List<WishList>> GetFollowingEventByUserIdAsync(Guid userId);
    Task<WishList?> GetFollowByUserAndEventIdsAsync(Guid userId, Guid eventId);
    Task<bool> UnfollowEventAsync(Guid wishListId);
    Task<WishList> CreateFollowEventAsync(WishList follow);
    Task<Event?> GetEventByIdAsync(Guid eventId);
    Task<List<WishList>> GetFollowersByEventAsync(Guid eventId);
} 