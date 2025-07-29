using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using MongoDB.Bson;
using IdentityService.Application.Interfaces;
using IdentityService.Application.Common;
using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.DTOs.Responses;
using SharedPref.Enums;
using System.Text.RegularExpressions;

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
                .Find(a => a.IsActive == false)
                .Project(a => a.AccountId.ToString())
                .ToListAsync();
        }

        public async Task<UserConfig?> GetUserConfigAsync(Guid userId)
        {
            return await _userConfigs.Find(c => c.UserId == userId.ToString()).FirstOrDefaultAsync();
        }

        public async Task<bool> UpdateUserConfigAsync(Guid userId, UpdateDefinition<UserConfig> update)
        {
            var result = await _userConfigs.UpdateOneAsync(c => c.UserId == userId.ToString(), update);
            return result.ModifiedCount > 0;
        }

        public async Task CreateUserConfigAsync(UserConfig userConfig)
        {
            await _userConfigs.InsertOneAsync(userConfig);
        }

        // New methods with filtering and account info
        public async Task<PaginatedResponseDto<UserWithAccountResponseDto>> GetUsersWithAccountInfoAsync(FilterDefinition<User> userFilter, FilterDefinition<Account> accountFilter, int page, int pageSize, string? sortBy = null, bool sortDescending = true)
        {
            // Implementation for existing method
            throw new NotImplementedException();
        }
        
        // New comprehensive search method
        public async Task<PaginatedResponseDto<UserAccountResponseDto>> GetUsersWithAccountFilterAsync(UserAccountFilterDto filter)
        {
            // Build aggregation pipeline to join User and Account collections
            var pipeline = new List<BsonDocument>();
            
            // Stage 1: Lookup Account information
            pipeline.Add(new BsonDocument("$lookup", new BsonDocument
            {
                { "from", "Accounts" },
                { "localField", "accountId" },
                { "foreignField", "_id" },
                { "as", "account" }
            }));
            
            // Stage 2: Unwind account array
            pipeline.Add(new BsonDocument("$unwind", new BsonDocument
            {
                { "path", "$account" },
                { "preserveNullAndEmptyArrays", false }
            }));
            
            // Stage 3: Build match filter
            var matchConditions = new List<BsonDocument>();
            
            // Role filter
            if (!string.IsNullOrWhiteSpace(filter.Role))
            {
                if (Enum.TryParse<Role>(filter.Role, true, out var role))
                {
                    matchConditions.Add(new BsonDocument("account.role", role.ToString()));
                }
            }
            
            // Status filters
            if (filter.IsActive.HasValue)
            {
                matchConditions.Add(new BsonDocument("account.isActive", filter.IsActive.Value));
            }
            
            if (filter.IsOnline.HasValue)
            {
                matchConditions.Add(new BsonDocument("account.isOnline", filter.IsOnline.Value));
            }
            
            if (filter.IsEmailVerified.HasValue)
            {
                matchConditions.Add(new BsonDocument("account.isEmailVerified", filter.IsEmailVerified.Value));
            }
            
            // Search term filter
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                var searchConditions = new List<BsonDocument>
                {
                    new BsonDocument("fullName", searchRegex),
                    new BsonDocument("email", searchRegex),
                    new BsonDocument("phone", searchRegex),
                    new BsonDocument("account.username", searchRegex),
                    new BsonDocument("account.email", searchRegex)
                };
                matchConditions.Add(new BsonDocument("$or", new BsonArray(searchConditions)));
            }
            
            if (matchConditions.Any())
            {
                pipeline.Add(new BsonDocument("$match", new BsonDocument("$and", new BsonArray(matchConditions))));
            }
            
            // Stage 4: Project to UserAccountResponseDto format
            pipeline.Add(new BsonDocument("$project", new BsonDocument
            {
                { "_id", 0 },
                { "UserId", "$_id" },
                { "FullName", "$fullName" },
                { "Phone", "$phone" },
                { "Email", "$email" },
                { "AvatarUrl", "$avatarUrl" },
                { "Gender", "$gender" },
                { "Dob", "$dob" },
                { "Location", "$location" },
                { "CreatedAt", "$createdAt" },
                { "AccountId", "$account._id" },
                { "Username", "$account.username" },
                { "Role", "$account.role" },
                { "IsActive", "$account.isActive" },
                { "IsEmailVerified", "$account.isEmailVerified" },
                { "IsOnline", "$account.isOnline" },
                { "LastActiveAt", "$account.lastActiveAt" },
                { "LastLogin", "$account.lastLogin" }
            }));
            
            // Stage 5: Sort (Online first, then by CreatedAt descending)
            var sortDefinition = new BsonDocument
            {
                { "IsOnline", -1 },  // Online first (descending)
                { "CreatedAt", -1 }  // Newest first
            };
            
            // Apply custom sort if specified
            if (!string.IsNullOrWhiteSpace(filter.SortBy))
            {
                sortDefinition = new BsonDocument();
                var sortDirection = filter.SortDescending ? -1 : 1;
                
                switch (filter.SortBy.ToLower())
                {
                    case "fullname":
                        sortDefinition.Add("FullName", sortDirection);
                        break;
                    case "username":
                        sortDefinition.Add("Username", sortDirection);
                        break;
                    case "email":
                        sortDefinition.Add("Email", sortDirection);
                        break;
                    case "createdat":
                        sortDefinition.Add("CreatedAt", sortDirection);
                        break;
                    case "lastactiveat":
                        sortDefinition.Add("LastActiveAt", sortDirection);
                        break;
                    case "lastlogin":
                        sortDefinition.Add("LastLogin", sortDirection);
                        break;
                    default:
                        // Default sort: Online first, then by CreatedAt
                        sortDefinition.Add("IsOnline", -1);
                        sortDefinition.Add("CreatedAt", -1);
                        break;
                }
            }
            
            pipeline.Add(new BsonDocument("$sort", sortDefinition));
            
            // Stage 6: Count total documents for pagination
            var countPipeline = new List<BsonDocument>(pipeline);
            countPipeline.Add(new BsonDocument("$count", "total"));
            
            var totalCount = 0;
            var countResult = await _users.Aggregate<BsonDocument>(countPipeline).FirstOrDefaultAsync();
            if (countResult != null)
            {
                totalCount = countResult["total"].AsInt32;
            }
            
            // Stage 7: Skip and limit for pagination
            var skip = (filter.Page - 1) * filter.PageSize;
            pipeline.Add(new BsonDocument("$skip", skip));
            pipeline.Add(new BsonDocument("$limit", filter.PageSize));
            
            // Execute aggregation
            var results = await _users.Aggregate<UserAccountResponseDto>(pipeline).ToListAsync();
            
            // Calculate pagination info
            var totalPages = (int)Math.Ceiling((double)totalCount / filter.PageSize);
            
            return new PaginatedResponseDto<UserAccountResponseDto>
            {
                Items = results,
                TotalItems = totalCount,
                TotalPages = totalPages,
                CurrentPage = filter.Page,
                HasNextPage = filter.Page < totalPages,
                HasPreviousPage = filter.Page > 1
            };
        }
    }
} 