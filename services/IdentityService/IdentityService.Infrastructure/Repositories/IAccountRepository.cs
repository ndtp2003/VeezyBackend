using Data.Mongo.Entities;

namespace IdentityService.Infrastructure.Repositories
{
    public interface IAccountRepository
    {
        Task<Account?> GetByIdAsync(Guid accountId);
        Task<Account?> GetByUsernameAsync(string username);
        Task<Account?> GetByEmailAsync(string email);
        Task<Account?> GetByUsernameOrEmailAsync(string usernameOrEmail);
        Task CreateAsync(Account account);
        Task<bool> UpdateAsync(Guid accountId, Action<Account> updateAction);
        Task<bool> DeleteAsync(Guid accountId);
    }
} 