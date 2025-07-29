using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
using SharedPref.Enums;
using MongoDB.Driver;

namespace IdentityService.Application.Interfaces
{
    public interface IUserRepository
    {
        // add notification
        Task CreateNotificationAsync(Notification notification);
        // Basic CRUD operations
        Task<User?> GetByIdAsync(Guid userId);
        Task<User?> GetByEmailAsync(string email);
        Task<User?> GetByAccountIdAsync(string accountId);
        Task CreateAsync(User user);
        Task<bool> UpdateAsync(Guid userId, UpdateDefinition<User> update);
        Task<bool> DeleteAsync(Guid userId);

        // Paginated queries
        Task<PaginatedResponseDto<User>> GetPaginatedUsersAsync(FilterDefinition<User> filter, int page, int pageSize);
        Task<PaginatedResponseDto<User>> GetAllUsersAsync(int page, int pageSize);
        Task<List<string>> GetAccountIdsByRoleAsync(Role role, bool isActive = true);
        Task<List<string>> GetInactiveAccountIdsAsync();

        // UserConfig operations
        Task<UserConfig?> GetUserConfigAsync(Guid userId);
        Task<bool> UpdateUserConfigAsync(Guid userId, UpdateDefinition<UserConfig> update);
        Task CreateUserConfigAsync(UserConfig userConfig);

        // New methods with filtering and account info
        Task<PaginatedResponseDto<UserWithAccountResponseDto>> GetUsersWithAccountInfoAsync(FilterDefinition<User> userFilter, FilterDefinition<Account> accountFilter, int page, int pageSize, string? sortBy = null, bool sortDescending = true);
        
        // New comprehensive search method
        Task<PaginatedResponseDto<UserAccountResponseDto>> GetUsersWithAccountFilterAsync(UserAccountFilterDto filter);
    }
} 