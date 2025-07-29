using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
using SharedPref.Enums;
using Microsoft.AspNetCore.Http;

namespace IdentityService.Application.Interfaces
{
    public interface IUserService
    {
        Task<ApiResponse<User>> GetUserByIdAsync(Guid userId);
        Task<ApiResponse<User>> GetUserByEmailAsync(string email);
        Task<ApiResponse<User>> GetUserByAccountIdAsync(string accountId);
        Task<ApiResponse<PaginatedResponseDto<User>>> GetAllUsersAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<User>>> GetAllAdminUsersAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<User>>> GetAllCustomerUsersAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<User>>> GetAllInactiveUsersAsync(int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<User>>> GetUsersByRoleAsync(Role role, int page, int pageSize);
        Task<ApiResponse<bool>> UpdateUserAsync(Guid userId, UpdateUserDto updateDto);
        Task<ApiResponse<UserConfigDto>> GetUserConfigAsync(Guid userId);
        Task<ApiResponse<bool>> UpdateUserConfigAsync(Guid userId, UserConfigDto configDto);
        Task<ApiResponse<string>> UpdateAvatarUrlAsync(Guid userId, IFormFile avatarFile);
        Task<ApiResponse<string>> GetUserAvatarUrlAsync(Guid userId);
        
        // New comprehensive search methods
        Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetUsersWithAccountFilterAsync(UserAccountFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllAdminsWithFilterAsync(UserAccountFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllCustomersWithFilterAsync(UserAccountFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllEventManagersWithFilterAsync(UserAccountFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllCollaboratorsWithFilterAsync(UserAccountFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<UserAccountResponseDto>>> GetAllInactiveUsersWithFilterAsync(UserAccountFilterDto filter);
    }
} 