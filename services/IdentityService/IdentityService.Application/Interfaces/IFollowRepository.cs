using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Responses;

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
} 