using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Responses;
using Microsoft.Extensions.Logging;

namespace IdentityService.Application.Interfaces;

public interface IFollowRepository
{
    Task<Follow> CreateFollowAsync(Follow follow);
    Task<bool> DeleteFollowAsync(Guid followId);
    Task<Follow?> GetFollowByIdAsync(Guid followId);
    Task<Follow?> GetFollowByUserIdsAsync(Guid followerId, Guid followingId);
    Task<List<Follow>> GetFollowersByEventManagerIdAsync(Guid eventManagerId);
    Task<List<Follow>> GetFollowingByUserIdAsync(Guid userId);
    Task<bool> IsFollowingAsync(Guid followerId, Guid followingId);
    Task<Account?> GetAccountByIdAsync(Guid accountId);
    Task<User?> GetUserByAccountIdAsync(Guid accountId);
    Task<List<WishList>>GetFollowingEventByUserIdAsync(Guid userId);
    Task<WishList?>GetFollowByUserAndEventIdsAsync(Guid userId, Guid eventId);
    Task<bool>UnfollowEventAsync(Guid wishListId);
    Task<WishList>CreateFollowEventAsync(WishList follow);
    Task<Event?>GetEventByIdAsync(Guid eventId);
} 