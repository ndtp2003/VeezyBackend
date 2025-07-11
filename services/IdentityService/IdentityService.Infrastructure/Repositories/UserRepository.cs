using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using IdentityService.Application.Interfaces;
using IdentityService.Application.Common;
using SharedPref.Enums;

namespace IdentityService.Infrastructure.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly IMongoCollection<User> _users;
        private readonly IMongoCollection<Account> _accounts;
        private readonly IMongoCollection<UserConfig> _userConfigs;
        private readonly IMongoCollection<Notification> _notifications;

        public UserRepository(MongoDbContext mongoDbContext)
        {
            _users = mongoDbContext.Users;
            _accounts = mongoDbContext.Accounts;
            _userConfigs = mongoDbContext.UserConfigs;
            _notifications = mongoDbContext.Notifications;
        }
        // add notification
        public async Task CreateNotificationAsync(Notification notification)
        {
            await _notifications.InsertOneAsync(notification);
        }
        // Basic CRUD operations
        public async Task<User?> GetByIdAsync(Guid userId)
        {
            return await _users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _users.Find(u => u.Email == email).FirstOrDefaultAsync();
        }

        public async Task<User?> GetByAccountIdAsync(string accountId)
        {
            return await _users.Find(u => u.AccountId == accountId).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(User user)
        {
            await _users.InsertOneAsync(user);
        }

        public async Task<bool> UpdateAsync(Guid userId, UpdateDefinition<User> update)
        {
            var result = await _users.UpdateOneAsync(u => u.UserId == userId, update);
            return result.ModifiedCount > 0;
        }

        public async Task<bool> DeleteAsync(Guid userId)
        {
            var result = await _users.DeleteOneAsync(u => u.UserId == userId);
            return result.DeletedCount > 0;
        }

        // Paginated queries
        public async Task<PaginatedResponseDto<User>> GetPaginatedUsersAsync(
            FilterDefinition<User> filter,
            int page,
            int pageSize)
        {
            var totalItems = await _users.CountDocumentsAsync(filter);
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            var skip = (page - 1) * pageSize;

            var users = await _users
                .Find(filter)
                .Skip(skip)
                .Limit(pageSize)
                .ToListAsync();

            return new PaginatedResponseDto<User>
            {
                Items = users,
                TotalItems = (int)totalItems,
                TotalPages = totalPages,
                CurrentPage = page,
                HasNextPage = page < totalPages,
                HasPreviousPage = page > 1
            };
        }

        public async Task<PaginatedResponseDto<User>> GetAllUsersAsync(int page, int pageSize)
        {
            return await GetPaginatedUsersAsync(Builders<User>.Filter.Empty, page, pageSize);
        }

        public async Task<List<string>> GetAccountIdsByRoleAsync(Role role, bool isActive = true)
        {
            return await _accounts
                .Find(a => a.Role == role && a.IsActive == isActive)
                .Project(a => a.AccountId.ToString())
                .ToListAsync();
        }

        public async Task<List<string>> GetInactiveAccountIdsAsync()
        {
            return await _accounts
                .Find(a => !a.IsActive)
                .Project(a => a.AccountId.ToString())
                .ToListAsync();
        }

        // UserConfig operations
        public async Task<UserConfig?> GetUserConfigAsync(Guid userId)
        {
            return await _userConfigs
                .Find(c => c.UserId == userId.ToString())
                .FirstOrDefaultAsync();
        }

        public async Task<bool> UpdateUserConfigAsync(Guid userId, UpdateDefinition<UserConfig> update)
        {
            var result = await _userConfigs
                .UpdateOneAsync(c => c.UserId == userId.ToString(), update);
            return result.ModifiedCount > 0;
        }

        public async Task CreateUserConfigAsync(UserConfig userConfig)
        {
            await _userConfigs.InsertOneAsync(userConfig);
        }
    }
} 