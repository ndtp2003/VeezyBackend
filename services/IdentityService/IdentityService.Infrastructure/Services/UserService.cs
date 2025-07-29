using Data.Mongo;
using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
using IdentityService.Application.Interfaces;
using MongoDB.Driver;
using SharedPref.Enums;
using Microsoft.AspNetCore.Http;
using Data.Postgre;
using IdentityService.Application.Mappings;
using IdentityService.Infrastructure.Repositories;

namespace IdentityService.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly SupabaseStorageService _supabaseStorage;
        private readonly IAccountRepository _accountRepository;

        public UserService(IUserRepository userRepository, SupabaseStorageService supabaseStorage, IAccountRepository accountRepository)
        {
            _userRepository = userRepository;
            _supabaseStorage = supabaseStorage;
            _accountRepository = accountRepository;
        }

        public async Task<ApiResponse<User>> GetUserByIdAsync(Guid userId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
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
                var user = await _userRepository.GetByEmailAsync(email);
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
                var user = await _userRepository.GetByAccountIdAsync(accountId);
                if (user == null)
                    return ApiResponse<User>.Fail(404, "User not found");

                return ApiResponse<User>.Success(user);
            }
            catch (Exception ex)
            {
                return ApiResponse<User>.Fail(500, "An error occurred while retrieving user information.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<User>>> GetAllUsersAsync(int page, int pageSize)
        {
            try
            {
                var result = await _userRepository.GetAllUsersAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<User>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<User>>.Fail(500, "An error occurred while retrieving users.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<User>>> GetAllAdminUsersAsync(int page, int pageSize)
        {
            try
            {
                var accountIds = await _userRepository.GetAccountIdsByRoleAsync(Role.Admin);
                var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
                var result = await _userRepository.GetPaginatedUsersAsync(filter, page, pageSize);
                return ApiResponse<PaginatedResponseDto<User>>.Success(result);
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
                var accountIds = await _userRepository.GetAccountIdsByRoleAsync(Role.Customer);
                var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
                var result = await _userRepository.GetPaginatedUsersAsync(filter, page, pageSize);
                return ApiResponse<PaginatedResponseDto<User>>.Success(result);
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
                var accountIds = await _userRepository.GetInactiveAccountIdsAsync();
                var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
                var result = await _userRepository.GetPaginatedUsersAsync(filter, page, pageSize);
                return ApiResponse<PaginatedResponseDto<User>>.Success(result);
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
                var accountIds = await _userRepository.GetAccountIdsByRoleAsync(role);
                var filter = Builders<User>.Filter.In(u => u.AccountId, accountIds);
                var result = await _userRepository.GetPaginatedUsersAsync(filter, page, pageSize);
                return ApiResponse<PaginatedResponseDto<User>>.Success(result);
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
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                    return ApiResponse<bool>.Fail(404, "User not found");

                // Validate input data
                var validationErrors = ValidationUtils.ValidateProfileUpdate(
                    updateDto.FullName,
                    updateDto.Email,
                    updateDto.Phone,
                    updateDto.Dob);

                if (validationErrors.Any())
                    return ApiResponse<bool>.Fail(400, string.Join("; ", validationErrors));

                var update = Builders<User>.Update
                    .Set(u => u.FullName, updateDto.FullName)
                    .Set(u => u.Phone, updateDto.Phone)
                    .Set(u => u.Email, updateDto.Email)
                    .Set(u => u.Gender, updateDto.Gender)
                    .Set(u => u.Dob, updateDto.Dob)
                    .Set(u => u.Location, updateDto.Location);

                var result = await _userRepository.UpdateAsync(userId, update);
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while updating user information.");
            }
        }

        public async Task<ApiResponse<UserConfigDto>> GetUserConfigAsync(Guid userId)
        {
            try
            {
                var userConfig = await _userRepository.GetUserConfigAsync(userId);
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

                var result = await _userRepository.UpdateUserConfigAsync(userId, update);
                if (!result)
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
                var user = await _userRepository.GetByIdAsync(userId);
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

                // Store current avatar URL for deletion later
                var currentAvatarUrl = user.AvatarUrl;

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
                var result = await _userRepository.UpdateAsync(userId, update);

                if (!result)
                    return ApiResponse<string>.Fail(500, "Failed to update avatar URL in database");

                // Delete old avatar from Supabase (if it's not a default avatar and exists)
                if (!string.IsNullOrEmpty(currentAvatarUrl) && IsCustomAvatar(currentAvatarUrl))
                {
                    try
                    {
                        await _supabaseStorage.DeleteImageAsync(currentAvatarUrl, "avatars");
                    }
                    catch (Exception ex)
                    {
                        // Log the error but don't fail the update since the new avatar was already uploaded
                        Console.WriteLine($"Warning: Failed to delete old avatar: {ex.Message}");
                    }
                }

                return ApiResponse<string>.Success(newAvatarUrl);
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.Fail(500, "An error occurred while updating avatar.");
            }
        }

        private bool IsCustomAvatar(string avatarUrl)
        {
            // Check if the avatar is not one of the default system avatars
            var defaultAvatars = new[]
            {
                "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/70105f1a-a136-43dd-b847-6d6278b646db.png", // Male default
                "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/eb0aca1f-4f71-46d4-90ee-e2b86a4c819f.jpg", // Female/Other default
                "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/f2247cf7-105b-439d-a2a1-d7490fca53b1.jpg"  // System logo
            };

            return !defaultAvatars.Contains(avatarUrl);
        }

        public async Task<ApiResponse<string>> GetUserAvatarUrlAsync(Guid userId)
        {
            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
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
        
        // New comprehensive search methods
        public async Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetUsersWithAccountFilterAsync(UserAccountFilterDto filter)
        {
            try
            {
                var result = await _userRepository.GetUsersWithAccountFilterAsync(filter);
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Fail(500, $"Error retrieving users with filter: {ex.Message}");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllAdminsWithFilterAsync(UserAccountFilterDto filter)
        {
            try
            {
                // Set role filter to Admin
                filter.Role = Role.Admin.ToString();
                var result = await _userRepository.GetUsersWithAccountFilterAsync(filter);
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Fail(500, $"Error retrieving admin users with filter: {ex.Message}");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllCustomersWithFilterAsync(UserAccountFilterDto filter)
        {
            try
            {
                // Set role filter to Customer
                filter.Role = Role.Customer.ToString();
                var result = await _userRepository.GetUsersWithAccountFilterAsync(filter);
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Fail(500, $"Error retrieving customer users with filter: {ex.Message}");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllCollaboratorsWithFilterAsync(UserAccountFilterDto filter)
        {
            try
            {
                // Set role filter to Collaborator
                filter.Role = Role.Collaborator.ToString();
                var result = await _userRepository.GetUsersWithAccountFilterAsync(filter);
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Fail(500, $"Error retrieving collaborator users with filter: {ex.Message}");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllEventManagersWithFilterAsync(UserAccountFilterDto filter)
        {
            try
            {
                // Set role filter to Collaborator
                filter.Role = Role.EventManager.ToString();
                var result = await _userRepository.GetUsersWithAccountFilterAsync(filter);
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Fail(500, $"Error retrieving collaborator users with filter: {ex.Message}");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllInactiveUsersWithFilterAsync(UserAccountFilterDto filter)
        {
            try
            {
                // Set IsActive filter to false
                filter.IsActive = false;
                var result = await _userRepository.GetUsersWithAccountFilterAsync(filter);
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>.Fail(500, $"Error retrieving inactive users with filter: {ex.Message}");
            }
        }
    }
} 