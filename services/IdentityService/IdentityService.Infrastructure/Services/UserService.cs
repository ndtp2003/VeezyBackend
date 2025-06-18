using Data.Mongo;
using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.Common;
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

        public async Task<ApiResponse<User>> GetUserByIdAsync(Guid userId)
        {
            try
            {
                var user = await _mongoDbContext.Users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<User>.Fail(404, "User not found");

                return ApiResponse<User>.Success(user);
            }
            catch (Exception ex)
            {
                return ApiResponse<User>.Fail(500, "An error occurred while retrieving user information.");
            }
        }

        public async Task<ApiResponse<User>> GetUserByEmailAsync(string email)
        {
            try
            {
                var user = await _mongoDbContext.Users.Find(u => u.Email == email).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<User>.Fail(404, "User not found");

                return ApiResponse<User>.Success(user);
            }
            catch (Exception ex)
            {
                return ApiResponse<User>.Fail(500, "An error occurred while retrieving user information.");
            }
        }

        public async Task<ApiResponse<User>> GetUserByAccountIdAsync(string accountId)
        {
            try
            {
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<User>.Fail(404, "User not found");

                return ApiResponse<User>.Success(user);
            }
            catch (Exception ex)
            {
                return ApiResponse<User>.Fail(500, "An error occurred while retrieving user information.");
            }
        }

        private async Task<ApiResponse<PaginatedResponseDto<User>>> GetPaginatedUsersAsync(
            FilterDefinition<User> filter,
            int page,
            int pageSize)
        {
            try
            {
                var totalItems = await _mongoDbContext.Users.CountDocumentsAsync(filter);
                var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
                var skip = (page - 1) * pageSize;

                var users = await _mongoDbContext.Users
                    .Find(filter)
                    .Skip(skip)
                    .Limit(pageSize)
                    .ToListAsync();

                var paginatedResponse = new PaginatedResponseDto<User>
                {
                    Items = users,
                    TotalItems = (int)totalItems,
                    TotalPages = totalPages,
                    CurrentPage = page,
                    HasNextPage = page < totalPages,
                    HasPreviousPage = page > 1
                };

                return ApiResponse<PaginatedResponseDto<User>>.Success(paginatedResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<User>>.Fail(500, "An error occurred while retrieving users.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<User>>> GetAllUsersAsync(int page, int pageSize)
        {
            return await GetPaginatedUsersAsync(Builders<User>.Filter.Empty, page, pageSize);
        }

        public async Task<ApiResponse<PaginatedResponseDto<User>>> GetAllAdminUsersAsync(int page, int pageSize)
        {
            try
            {
                // Lấy danh sách AccountId có role Admin
                var accountIds = await _mongoDbContext.Accounts
                    .Find(a => a.Role == Role.Admin && a.IsActive)
                    .Project(a => a.AccountId.ToString())
                    .ToListAsync();

                var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
                return await GetPaginatedUsersAsync(filter, page, pageSize);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<User>>.Fail(500, "An error occurred while retrieving admin users.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<User>>> GetAllCustomerUsersAsync(int page, int pageSize)
        {
            try
            {
                // Lấy danh sách AccountId có role Customer
                var accountIds = await _mongoDbContext.Accounts
                    .Find(a => a.Role == Role.Customer && a.IsActive)
                    .Project(a => a.AccountId.ToString())
                    .ToListAsync();

                var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
                return await GetPaginatedUsersAsync(filter, page, pageSize);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<User>>.Fail(500, "An error occurred while retrieving customer users.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<User>>> GetAllInactiveUsersAsync(int page, int pageSize)
        {
            try
            {
                // Lấy danh sách AccountId có trạng thái inactive
                var accountIds = await _mongoDbContext.Accounts
                    .Find(a => !a.IsActive)
                    .Project(a => a.AccountId.ToString())
                    .ToListAsync();

                var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
                return await GetPaginatedUsersAsync(filter, page, pageSize);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<User>>.Fail(500, "An error occurred while retrieving inactive users.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<User>>> GetUsersByRoleAsync(Role role, int page, int pageSize)
        {
            try
            {
                // Lấy danh sách AccountId có role tương ứng và đang active
                var accountIds = await _mongoDbContext.Accounts
                    .Find(a => a.Role == role && a.IsActive)
                    .Project(a => a.AccountId.ToString())
                    .ToListAsync();

                var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
                return await GetPaginatedUsersAsync(filter, page, pageSize);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<User>>.Fail(500, "An error occurred while retrieving users by role.");
            }
        }

        public async Task<ApiResponse<bool>> UpdateUserAsync(Guid userId, UpdateUserDto updateDto)
        {
            try
            {
                var user = await _mongoDbContext.Users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<bool>.Fail(404, "User not found");

                var update = Builders<User>.Update
                    .Set(u => u.FullName, updateDto.FullName)
                    .Set(u => u.Phone, updateDto.Phone)
                    .Set(u => u.Email, updateDto.Email)
                    //.Set(u => u.AvatarUrl, updateDto.AvatarUrl)
                    .Set(u => u.Gender, updateDto.Gender)
                    .Set(u => u.Dob, updateDto.Dob)
                    .Set(u => u.Location, updateDto.Location);
                    //.Set(u => u.Categories, updateDto.Categories);

                var result = await _mongoDbContext.Users.UpdateOneAsync(u => u.UserId == userId, update);
                
                /*if (result.ModifiedCount == 0)
                    return ApiResponse<bool>.Fail(400, "No changes were made to the user");*/

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while updating user information.");
            }
        }

        /*public async Task<ApiResponse<bool>> UpdateUserCategoriesAsync(Guid userId, List<Category> categories)
        {
            try
            {
                var user = await _mongoDbContext.Users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<bool>.Fail(404, "User not found");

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

                if (result.ModifiedCount == 0)
                    return ApiResponse<bool>.Fail(400, "No changes were made to user categories");

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while updating user categories.");
            }
        }*/

        public async Task<ApiResponse<UserConfigDto>> GetUserConfigAsync(Guid userId)
        {
            try
            {
                var userConfig = await _mongoDbContext.UserConfigs
                    .Find(c => c.UserId == userId.ToString())
                    .FirstOrDefaultAsync();

                if (userConfig == null)
                    return ApiResponse<UserConfigDto>.Fail(404, "User config not found");

                var configDto = new UserConfigDto
                {
                    Language = userConfig.Language,
                    Theme = userConfig.Theme,
                    ReceiveEmail = userConfig.ReceiveEmail,
                    ReceiveNotify = userConfig.ReceiveNotify
                };

                return ApiResponse<UserConfigDto>.Success(configDto);
            }
            catch (Exception ex)
            {
                return ApiResponse<UserConfigDto>.Fail(500, "An error occurred while retrieving user configuration.");
            }
        }

        public async Task<ApiResponse<bool>> UpdateUserConfigAsync(Guid userId, UserConfigDto configDto)
        {
            try
            {
                var update = Builders<UserConfig>.Update
                    .Set(c => c.Language, configDto.Language)
                    .Set(c => c.Theme, configDto.Theme)
                    .Set(c => c.ReceiveEmail, configDto.ReceiveEmail)
                    .Set(c => c.ReceiveNotify, configDto.ReceiveNotify)
                    .Set(c => c.UpdatedAt, DateTime.UtcNow);

                var result = await _mongoDbContext.UserConfigs
                    .UpdateOneAsync(c => c.UserId == userId.ToString(), update);

                if (result.ModifiedCount == 0)
                    return ApiResponse<bool>.Fail(404, "User config not found or no changes were made");

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while updating user configuration.");
            }
        }

        public async Task<ApiResponse<string>> UpdateAvatarUrlAsync(Guid userId, IFormFile avatarFile)
        {
            try
            {
                // Check if user exists
                var user = await _mongoDbContext.Users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<string>.Fail(404, "User not found");

                // Validate file
                if (avatarFile == null || avatarFile.Length == 0)
                    return ApiResponse<string>.Fail(400, "No file provided");

                // Check file size (limit to 5MB)
                if (avatarFile.Length > 5 * 1024 * 1024)
                    return ApiResponse<string>.Fail(400, "File size cannot exceed 5MB");

                // Check file type
                var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif" };
                if (!allowedTypes.Contains(avatarFile.ContentType.ToLower()))
                    return ApiResponse<string>.Fail(400, "Only JPEG, PNG, and GIF files are allowed");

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
                    return ApiResponse<string>.Fail(500, "Failed to update avatar URL in database");

                return ApiResponse<string>.Success(newAvatarUrl);
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.Fail(500, "An error occurred while updating avatar.");
            }
        }

        public async Task<ApiResponse<string>> GetUserAvatarUrlAsync(Guid userId)
        {
            try
            {
                var user = await _mongoDbContext.Users.Find(u => u.UserId == userId).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<string>.Fail(404, "User not found");

                if (string.IsNullOrEmpty(user.AvatarUrl))
                    return ApiResponse<string>.Fail(404, "User has no avatar");

                return ApiResponse<string>.Success(user.AvatarUrl);
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.Fail(500, "An error occurred while retrieving user avatar.");
            }
        }
    }
} 