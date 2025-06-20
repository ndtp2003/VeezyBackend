using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using IdentityService.Application.Interfaces;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
using IdentityService.Application.Mappings;
using SharedPref.Enums;

namespace IdentityService.Infrastructure.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly IMongoCollection<Account> _accounts;
        private readonly IMongoCollection<User> _users;
        private readonly IMongoCollection<UserConfig> _userConfigs;

        public AccountRepository(MongoDbContext mongoDbContext)
        {
            _accounts = mongoDbContext.Accounts;
            _users = mongoDbContext.Users;
            _userConfigs = mongoDbContext.UserConfigs;
        }

        // Basic CRUD operations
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

        // Paginated queries
        public async Task<PaginatedResponseDto<AccountResponseDto>> GetPaginatedAccountsAsync(
            FilterDefinition<Account> filter,
            int page,
            int pageSize)
        {
            var skip = (page - 1) * pageSize;
            var accounts = await _accounts
                .Find(filter)
                .Skip(skip)
                .Limit(pageSize)
                .ToListAsync();

            var totalItems = await _accounts.CountDocumentsAsync(filter);
            var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            var accountResponses = new List<AccountResponseDto>();
            foreach (var account in accounts)
            {
                var user = await _users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    var userConfig = await _userConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                    accountResponses.Add(IdentityMappingProfile.MapToResponseDto(account, user, userConfig));
                }
            }

            return new PaginatedResponseDto<AccountResponseDto>
            {
                Items = accountResponses,
                TotalItems = (int)totalItems,
                TotalPages = totalPages,
                CurrentPage = page,
                HasNextPage = page < totalPages,
                HasPreviousPage = page > 1
            };
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Empty;
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllAdminsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.Admin);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllUsersAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.Customer);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllEventManagersAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.EventManager);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllCollaboratorsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.Collaborator);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllBlockedUsersAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsActive, false);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllInactiveAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsActive, false);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllOnlineAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsOnline, true);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllOfflineAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsOnline, false);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseForCollaboratorDto>> GetAllCollaboratorsByEventManagerAsync(int page, int pageSize, Guid accountId)
        {
            // This will need to be implemented based on your business logic
            // For now, return empty result
            return new PaginatedResponseDto<AccountResponseForCollaboratorDto>
            {
                Items = new List<AccountResponseForCollaboratorDto>(),
                TotalItems = 0,
                TotalPages = 0,
                CurrentPage = page,
                HasNextPage = false,
                HasPreviousPage = false
            };
        }
    }
} 