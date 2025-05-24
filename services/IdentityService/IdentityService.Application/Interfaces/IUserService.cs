using Data.Mongo.Entities;
using IdentityService.Application.DTOs;
using SharedPref.Enums;
using Microsoft.AspNetCore.Http;

namespace IdentityService.Application.Interfaces
{
    public interface IUserService
    {
        Task<User> GetUserByIdAsync(Guid userId);
        Task<User> GetUserByEmailAsync(string email);
        Task<User> GetUserByAccountIdAsync(string accountId);
        Task<PaginatedResponseDto<User>> GetAllUsersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<User>> GetAllAdminUsersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<User>> GetAllCustomerUsersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<User>> GetAllInactiveUsersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<User>> GetUsersByRoleAsync(Role role, int page, int pageSize);
        Task<bool> UpdateUserAsync(Guid userId, User updateDto);
        Task<bool> UpdateUserCategoriesAsync(Guid userId, List<Category> categories);
        Task<UserConfigDto> GetUserConfigAsync(Guid userId);
        Task<bool> UpdateUserConfigAsync(Guid userId, UserConfigDto configDto);
        Task<string> UpdateAvatarUrlAsync(Guid userId, IFormFile avatarFile);
        Task<string> GetUserAvatarUrlAsync(Guid userId);
    }
} 