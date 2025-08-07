using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using IdentityService.Application.Interfaces;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
using IdentityService.Application.Mappings;
using SharedPref.Enums;
using System.Text.RegularExpressions;

namespace IdentityService.Infrastructure.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly IMongoCollection<Account> _accounts;
        private readonly IMongoCollection<User> _users;
        private readonly IMongoCollection<UserConfig> _userConfigs;
        private readonly IMongoCollection<EventCollaborator> _eventCollaborators;

        public AccountRepository(MongoDbContext mongoDbContext)
        {
            _accounts = mongoDbContext.Accounts;
            _users = mongoDbContext.Users;
            _userConfigs = mongoDbContext.UserConfigs;
            _eventCollaborators = mongoDbContext.EventCollaborators;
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

        public async Task<Account?> GetVerifiedAccountByEmailIgnoreCaseAsync(string email)
        {
            var filter = Builders<Account>.Filter.And(
                Builders<Account>.Filter.Regex(x => x.Email, new MongoDB.Bson.BsonRegularExpression($"^{Regex.Escape(email)}$", "i")),
                Builders<Account>.Filter.Eq(x => x.IsEmailVerified, true)
            );
            return await _accounts.Find(filter).FirstOrDefaultAsync();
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

        /*public async Task<PaginatedResponseDto<AccountResponseForCollaboratorDto>> GetAllCollaboratorsByEventManagerAsync(int page, int pageSize, Guid accountId)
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
        }*/
        public async Task<PaginatedResponseDto<AccountResponseForCollaboratorDto>> GetAllCollaboratorsByEventManagerAsync(int page, int pageSize, Guid accountId)
        {
            try
            {
                // Validate input parameters
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 10;
                if (pageSize > 100) pageSize = 100;

                string eventManagerId = accountId.ToString();

                // Step 1: Get unique collaborator account IDs from EventCollaborator collection
                // Note: You'll need to add IMongoCollection<EventCollaborator> _eventCollaborators to constructor
                var collaboratorFilter = Builders<EventCollaborator>.Filter.Eq(ec => ec.AddedBy, eventManagerId);

                var collaborators = await _eventCollaborators
                    .Find(collaboratorFilter)
                    .ToListAsync();

                // Get unique account IDs (as strings first, then convert to Guid)
                var uniqueAccountIdStrings = collaborators
                    .Select(ec => ec.AccountId)
                    .Where(id => !string.IsNullOrEmpty(id))
                    .Distinct()
                    .ToList();

                // Convert to Guid list for querying accounts
                var uniqueAccountIds = uniqueAccountIdStrings
                    .Where(id => Guid.TryParse(id, out _))
                    .Select(id => Guid.Parse(id))
                    .ToList();

                var totalItems = uniqueAccountIds.Count;
                var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);
                var skip = (page - 1) * pageSize;

                // Apply pagination to account IDs
                var paginatedAccountIds = uniqueAccountIds
                    .Skip(skip)
                    .Take(pageSize)
                    .ToList();

                // Step 2: Get account details for the paginated IDs
                var accountFilter = Builders<Account>.Filter.In(a => a.AccountId, paginatedAccountIds);
                var accounts = await _accounts
                    .Find(accountFilter)
                    .ToListAsync();

                // Step 3: Get corresponding User data for each account to build complete response
                var collaboratorDtos = new List<AccountResponseForCollaboratorDto>();

                foreach (var account in accounts)
                {
                    var user = await _users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                    if (user != null)
                    {
                        collaboratorDtos.Add(new AccountResponseForCollaboratorDto
                        {
                            AccountId = account.AccountId,
                            UserId = user.UserId,
                            Username = account.Username,
                            FullName = user.FullName, // Assuming FullName is in User entity
                            Email = account.Email
                        });
                    }
                }

                return new PaginatedResponseDto<AccountResponseForCollaboratorDto>
                {
                    Items = collaboratorDtos,
                    TotalItems = totalItems,
                    TotalPages = totalPages,
                    CurrentPage = page,
                    HasNextPage = page < totalPages,
                    HasPreviousPage = page > 1
                };
            }
            catch (Exception ex)
            {
                // Return empty result in case of error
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
} 