using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
using MongoDB.Driver;

namespace IdentityService.Application.Interfaces
{
    public interface IAccountRepository
    {
        // Basic CRUD operations
        Task<Account?> GetByIdAsync(Guid accountId);
        Task<Account?> GetByUsernameAsync(string username);
        Task<Account?> GetByEmailAsync(string email);
        Task<Account?> GetByUsernameOrEmailAsync(string usernameOrEmail);
        Task<Account?> GetVerifiedAccountByEmailIgnoreCaseAsync(string email);
        Task CreateAsync(Account account);
        Task<bool> UpdateAsync(Guid accountId, Action<Account> updateAction);
        Task<bool> DeleteAsync(Guid accountId);

        // Paginated queries from AccountService
        Task<PaginatedResponseDto<AccountResponseDto>> GetPaginatedAccountsAsync(FilterDefinition<Account> filter, int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllAccountsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllAdminsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllUsersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllEventManagersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllCollaboratorsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllBlockedUsersAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllInactiveAccountsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllOnlineAccountsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseDto>> GetAllOfflineAccountsAsync(int page, int pageSize);
        Task<PaginatedResponseDto<AccountResponseForCollaboratorDto>> GetAllCollaboratorsByEventManagerAsync(int page, int pageSize, Guid accountId);
    }
} 