using Data.Mongo;
using Data.Mongo.Entities;
using IdentityService.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace IdentityService.Infrastructure.Repositories;

public class FollowRepository : IFollowRepository
{
    private readonly IMongoCollection<Follow> _follows;
    private readonly IMongoCollection<Account> _accounts;
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<Event> _events;
    private readonly IMongoCollection<WishList> _wishList;
    private readonly ILogger<FollowRepository> _logger;

    public FollowRepository(IOptions<MongoDbSettings> settings, ILogger<FollowRepository> logger)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _follows = database.GetCollection<Follow>("Follows");
        _accounts = database.GetCollection<Account>("Accounts");
        _users = database.GetCollection<User>("Users");
        _logger = logger;
        _events = database.GetCollection<Event>("Events");
        _wishList = database.GetCollection<WishList>("WishLists");
    }

    public async Task<Follow> CreateFollowAsync(Follow follow)
    {
        try
        {
            _logger.LogInformation("Creating/Updating follow relationship. FollowId: {FollowId}", follow.FollowId);
            
            var filter = Builders<Follow>.Filter.Eq(f => f.FollowId, follow.FollowId);
            var options = new ReplaceOptions { IsUpsert = true };
            
            await _follows.ReplaceOneAsync(filter, follow, options);
            _logger.LogInformation("Successfully created/updated follow relationship. FollowId: {FollowId}", follow.FollowId);
            
            return follow;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating/updating follow relationship. FollowId: {FollowId}", follow.FollowId);
            throw;
        }
    }

    public async Task<bool> DeleteFollowAsync(Guid followId)
    {
        var result = await _follows.DeleteOneAsync(f => f.FollowId == followId);
        return result.DeletedCount > 0;
    }

    public async Task<Follow?> GetFollowByIdAsync(Guid followId)
    {
        return await _follows.Find(f => f.FollowId == followId).FirstOrDefaultAsync();
    }

    public async Task<Follow?> GetFollowByUserIdsAsync(Guid followerUserId, Guid followingUserId)
    {
        try
        {
            _logger.LogInformation("Getting follow relationship. FollowerUserId: {FollowerUserId}, FollowingUserId: {FollowingUserId}", 
                followerUserId, followingUserId);

            var follow = await _follows.Find(f => f.FollowerId == followerUserId && f.FollowingId == followingUserId).FirstOrDefaultAsync();
            
            if (follow == null)
            {
                _logger.LogInformation("No follow relationship found. FollowerUserId: {FollowerUserId}, FollowingUserId: {FollowingUserId}", 
                    followerUserId, followingUserId);
            }
            else
            {
                _logger.LogInformation("Found follow relationship. FollowId: {FollowId}, IsActive: {IsActive}", 
                    follow.FollowId, follow.IsActive);
            }

            return follow;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting follow relationship. FollowerUserId: {FollowerUserId}, FollowingUserId: {FollowingUserId}", 
                followerUserId, followingUserId);
            throw;
        }
    }

    public async Task<List<Follow>> GetFollowersByEventManagerUserIdAsync(Guid eventManagerUserId)
    {
        return await _follows.Find(f => f.FollowingId == eventManagerUserId && f.IsActive).ToListAsync();
    }

    public async Task<List<Follow>> GetFollowingByUserIdAsync(Guid userId)
    {
        return await _follows.Find(f => f.FollowerId == userId && f.IsActive).ToListAsync();
    }

    public async Task<bool> IsFollowingAsync(Guid followerUserId, Guid followingUserId)
    {
        return await _follows.Find(f => f.FollowerId == followerUserId && f.FollowingId == followingUserId && f.IsActive).AnyAsync();
    }

    public async Task<Account?> GetAccountByIdAsync(Guid accountId)
    {
        return await _accounts.Find(a => a.AccountId == accountId).FirstOrDefaultAsync();
    }

    public async Task<User?> GetUserByAccountIdAsync(Guid accountId)
    {
        return await _users.Find(u => u.AccountId.ToString() == accountId.ToString()).FirstOrDefaultAsync();
    }

    public async Task<User?> GetUserByUserIdAsync(Guid userId)
    {
        return await _users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
    }

    public async Task<List<WishList>> GetFollowingEventByUserIdAsync(Guid userId)
    {
        return await _wishList.Find(w => w.UserId == userId).ToListAsync();
    }

    public async Task<WishList?> GetFollowByUserAndEventIdsAsync(Guid userId, Guid eventId)
    {
        return await _wishList.Find(w => w.UserId == userId && w.EventId == eventId).FirstOrDefaultAsync();
    }

    public async Task<bool> UnfollowEventAsync(Guid wishListId)
    {
        return await _wishList.DeleteOneAsync(w => w.WishListId == wishListId).ContinueWith(task => task.Result.DeletedCount > 0);
    }

    public async Task<WishList> CreateFollowEventAsync(WishList follow)
    {
        return await _wishList.ReplaceOneAsync(
            w => w.WishListId == follow.WishListId,
            follow,
            new ReplaceOptions { IsUpsert = true }
        ).ContinueWith(task => follow);
    }

    public async Task<Event?> GetEventByIdAsync(Guid eventId)
    {
        return await _events.Find(e => e.EventId == eventId).FirstOrDefaultAsync();
    }
    public async Task<List<WishList>> GetFollowersByEventAsync(Guid eventId)
    {
        return await _wishList.Find(w => w.EventId == eventId).ToListAsync();
    }
} 