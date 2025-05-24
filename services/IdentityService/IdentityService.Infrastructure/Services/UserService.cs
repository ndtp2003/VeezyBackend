using Data.Mongo;
using Data.Mongo.Entities;
using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;
using MongoDB.Driver;
using SharedPref.Enums;
using Microsoft.AspNetCore.Http;
using Data.Postgre;

namespace IdentityService.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly MongoDbContext _mongoDbContext;
        private readonly SupabaseStorageService _supabaseStorage;

        public UserService(MongoDbContext mongoDbContext, SupabaseStorageService supabaseStorage)
        {
            _mongoDbContext = mongoDbContext;
            _supabaseStorage = supabaseStorage;
        }

        public async Task<User> GetUserByIdAsync(Guid userId)
        {
            return await _mongoDbContext.Users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
        }

        public async Task<User> GetUserByEmailAsync(string email)
        {
            return await _mongoDbContext.Users.Find(u => u.Email == email).FirstOrDefaultAsync();
        }

        public async Task<User> GetUserByAccountIdAsync(string accountId)
        {
            return await _mongoDbContext.Users.Find(u => u.AccountId == accountId).FirstOrDefaultAsync();
        }

        private async Task<PaginatedResponseDto<User>> GetPaginatedUsersAsync(
            FilterDefinition<User> filter,
            int page,
            int pageSize)
        {
            var totalItems = await _mongoDbContext.Users.CountDocumentsAsync(filter);
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            var skip = (page - 1) * pageSize;

            var users = await _mongoDbContext.Users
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

        public async Task<PaginatedResponseDto<User>> GetAllAdminUsersAsync(int page, int pageSize)
        {
            // Lấy danh sách AccountId có role Admin
            var accountIds = await _mongoDbContext.Accounts
                .Find(a => a.Role == Role.Admin && a.IsActive)
                .Project(a => a.AccountId.ToString())
                .ToListAsync();

            var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
            return await GetPaginatedUsersAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<User>> GetAllCustomerUsersAsync(int page, int pageSize)
        {
            // Lấy danh sách AccountId có role Customer
            var accountIds = await _mongoDbContext.Accounts
                .Find(a => a.Role == Role.Customer && a.IsActive)
                .Project(a => a.AccountId.ToString())
                .ToListAsync();

            var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
            return await GetPaginatedUsersAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<User>> GetAllInactiveUsersAsync(int page, int pageSize)
        {
            // Lấy danh sách AccountId có trạng thái inactive
            var accountIds = await _mongoDbContext.Accounts
                .Find(a => !a.IsActive)
                .Project(a => a.AccountId.ToString())
                .ToListAsync();

            var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
            return await GetPaginatedUsersAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<User>> GetUsersByRoleAsync(Role role, int page, int pageSize)
        {
            // Lấy danh sách AccountId có role tương ứng và đang active
            var accountIds = await _mongoDbContext.Accounts
                .Find(a => a.Role == role && a.IsActive)
                .Project(a => a.AccountId.ToString())
                .ToListAsync();

            var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
            return await GetPaginatedUsersAsync(filter, page, pageSize);
        }

        public async Task<bool> UpdateUserAsync(Guid userId, User updateDto)
        {
            var update = Builders<User>.Update
                .Set(u => u.FullName, updateDto.FullName)
                .Set(u => u.Phone, updateDto.Phone)
                .Set(u => u.Email, updateDto.Email)
                .Set(u => u.AvatarUrl, updateDto.AvatarUrl)
                .Set(u => u.Gender, updateDto.Gender)
                .Set(u => u.Dob, updateDto.Dob)
                .Set(u => u.Location, updateDto.Location)
                .Set(u => u.Categories, updateDto.Categories);

            var result = await _mongoDbContext.Users.UpdateOneAsync(u => u.UserId == userId, update);
            return result.ModifiedCount > 0;
        }

        public async Task<bool> UpdateUserCategoriesAsync(Guid userId, List<Category> categories)
        {
            var user = await _mongoDbContext.Users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
            if (user == null)
                return false;

            // Get existing categories
            var existingCategories = user.Categories ?? new List<Category>();

            // Add new categories that don't already exist
            foreach (var category in categories)
            {
                if (!existingCategories.Any(c => c.CategoryId == category.CategoryId))
                {
                    existingCategories.Add(category);
                }
            }

            // Update user with combined categories
            var update = Builders<User>.Update.Set(u => u.Categories, existingCategories);
            var result = await _mongoDbContext.Users.UpdateOneAsync(u => u.UserId == userId, update);

            return result.ModifiedCount > 0;
        }

        public async Task<UserConfigDto> GetUserConfigAsync(Guid userId)
        {
            var userConfig = await _mongoDbContext.UserConfigs
                .Find(c => c.UserId == userId.ToString())
                .FirstOrDefaultAsync();

            if (userConfig == null)
                throw new Exception("User config not found");

            return new UserConfigDto
            {
                Language = userConfig.Language,
                Theme = userConfig.Theme,
                ReceiveEmail = userConfig.ReceiveEmail,
                ReceiveNotify = userConfig.ReceiveNotify
            };
        }

        public async Task<bool> UpdateUserConfigAsync(Guid userId, UserConfigDto configDto)
        {
            var update = Builders<UserConfig>.Update
                .Set(c => c.Language, configDto.Language)
                .Set(c => c.Theme, configDto.Theme)
                .Set(c => c.ReceiveEmail, configDto.ReceiveEmail)
                .Set(c => c.ReceiveNotify, configDto.ReceiveNotify)
                .Set(c => c.UpdatedAt, DateTime.UtcNow);

            var result = await _mongoDbContext.UserConfigs
                .UpdateOneAsync(c => c.UserId == userId.ToString(), update);

            return result.ModifiedCount > 0;
        }

        public async Task<string> UpdateAvatarUrlAsync(Guid userId, IFormFile avatarFile)
        {
            // Check if user exists
            var user = await _mongoDbContext.Users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
            if (user == null)
                throw new Exception("User not found");

            // Upload new avatar to Supabase
            using var stream = avatarFile.OpenReadStream();
            var fileName = $"{userId}_{DateTime.UtcNow.Ticks}{Path.GetExtension(avatarFile.FileName)}";
            var newAvatarUrl = await _supabaseStorage.UploadImageAsync(stream, fileName, "avatars");

            // Ensure the URL is in the correct format for public access
            if (!newAvatarUrl.Contains("/public/"))
            {
                newAvatarUrl = newAvatarUrl.Replace("/object/", "/object/public/");
            }

            // Update user's avatar URL in database
            var update = Builders<User>.Update.Set(u => u.AvatarUrl, newAvatarUrl);
            var result = await _mongoDbContext.Users.UpdateOneAsync(u => u.UserId == userId, update);

            if (result.ModifiedCount == 0)
                throw new Exception("Failed to update avatar URL");

            return newAvatarUrl;
        }

        public async Task<string> GetUserAvatarUrlAsync(Guid userId)
        {
            var user = await _mongoDbContext.Users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
            if (user == null)
                throw new Exception("User not found");

            if (string.IsNullOrEmpty(user.AvatarUrl))
                throw new Exception("User has no avatar");

            return user.AvatarUrl;
        }
    }
} 