using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;

namespace IdentityService.Infrastructure.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly IMongoCollection<Account> _accounts;

        public AccountRepository(MongoDbContext mongoDbContext)
        {
            _accounts = mongoDbContext.Accounts;
        }

        public async Task<Account?> GetByIdAsync(Guid accountId)
        {
            return await _accounts.Find(x => x.AccountId == accountId).FirstOrDefaultAsync();
        }

        public async Task<Account?> GetByUsernameAsync(string username)
        {
            return await _accounts.Find(x => x.Username == username).FirstOrDefaultAsync();
        }

        public async Task<Account?> GetByEmailAsync(string email)
        {
            return await _accounts.Find(x => x.Email == email).FirstOrDefaultAsync();
        }

        public async Task<Account?> GetByUsernameOrEmailAsync(string usernameOrEmail)
        {
            return await _accounts.Find(x => x.Username == usernameOrEmail || x.Email == usernameOrEmail).FirstOrDefaultAsync();
        }

        public async Task CreateAsync(Account account)
        {
            await _accounts.InsertOneAsync(account);
        }

        public async Task<bool> UpdateAsync(Guid accountId, Action<Account> updateAction)
        {
            var account = await GetByIdAsync(accountId);
            if (account == null) return false;

            updateAction(account);
            var result = await _accounts.ReplaceOneAsync(x => x.AccountId == accountId, account);
            return result.ModifiedCount > 0;
        }

        public async Task<bool> DeleteAsync(Guid accountId)
        {
            var result = await _accounts.DeleteOneAsync(x => x.AccountId == accountId);
            return result.DeletedCount > 0;
        }
    }
} 