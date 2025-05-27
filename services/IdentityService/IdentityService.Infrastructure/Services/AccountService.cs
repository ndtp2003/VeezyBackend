using Data.Mongo;
using Data.Mongo.Entities;
using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;
using IdentityService.Infrastructure.Repositories;
using IdentityService.Infrastructure.Entities;
using SharedPref.Enums;
using BCrypt.Net;
using MongoDB.Driver;

namespace IdentityService.Infrastructure.Services
{
    public class AccountService : IAccountService
    {
        private readonly IAccountRepository _accountRepository;
        private readonly IJwtService _jwtService;
        private readonly IEmailService _emailService;
        private readonly MongoDbContext _mongoDbContext;
        private readonly ISignalRService _signalRService;

        public AccountService(
            IAccountRepository accountRepository, 
            IJwtService jwtService, 
            IEmailService emailService,
            MongoDbContext mongoDbContext,
            ISignalRService signalRService)
        {
            _accountRepository = accountRepository;
            _jwtService = jwtService;
            _emailService = emailService;
            _mongoDbContext = mongoDbContext;
            _signalRService = signalRService;
        }

        private string GenerateVerificationCode()
        {
            return new Random().Next(100000, 999999).ToString();
        }

        private async Task<Data.Mongo.Entities.VerificationCode> CreateVerificationCodeAsync(string email, string type)
        {
            var verificationCode = new Data.Mongo.Entities.VerificationCode
            {
                VerificationId = Guid.NewGuid(),
                Email = email,
                Code = GenerateVerificationCode(),
                Type = type,
                IsUsed = false,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15),
                CreatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.VerificationCodes.InsertOneAsync(verificationCode);
            return verificationCode;
        }

        private async Task<Data.Mongo.Entities.VerificationCode?> GetValidVerificationCodeAsync(string email, string code, string type)
        {
            return await _mongoDbContext.VerificationCodes
                .Find(v => v.Email == email && 
                          v.Code == code && 
                          v.Type == type && 
                          !v.IsUsed && 
                          v.ExpiresAt > DateTime.UtcNow)
                .FirstOrDefaultAsync();
        }

        private string GetDefaultAvatar(Gender gender)
        {
            return gender switch
            {
                Gender.Male => "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/70105f1a-a136-43dd-b847-6d6278b646db.png",
                Gender.Female => "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/eb0aca1f-4f71-46d4-90ee-e2b86a4c819f.jpg",
                _ => throw new ArgumentException("Invalid gender")
            };
        }

        public async Task<Messenger> RegisterAsync(RegisterAccountDto registerDto)
        {
            // Check if username or email already exists
            var existingAccount = await _accountRepository.GetByUsernameOrEmailAsync(registerDto.Username);
            var existingEmail = await _accountRepository.GetByUsernameOrEmailAsync(registerDto.Email);
            if (existingAccount != null || existingEmail != null)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Username or email already exists"
                };

            // Validate role
            if (registerDto.Role != Role.Customer && registerDto.Role != Role.EventManager)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Invalid role"
                };

            // Create Account entity first
            var accountId = Guid.NewGuid();
            var account = new Account
            {
                AccountId = accountId,
                Username = registerDto.Username,
                Email = registerDto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                Role = registerDto.Role,
                IsActive = true,
                IsEmailVerified = false,
                CreatedAt = DateTime.UtcNow,
                LastLogin = DateTime.UtcNow
            };

            await _accountRepository.CreateAsync(account);

            // Create User entity with a different ID
            var userId = Guid.NewGuid();
            var user = new User
            {
                UserId = userId,
                AccountId = accountId.ToString(),
                FullName = registerDto.FullName,
                Email = registerDto.Email,
                Phone = registerDto.Phone,
                Gender = registerDto.Gender,
                Dob = registerDto.DateOfBirth,
                AvatarUrl = GetDefaultAvatar(registerDto.Gender),
                CreatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.Users.InsertOneAsync(user);

            // Create default user config
            var userConfig = new UserConfig
            {
                UserConfigId = Guid.NewGuid(),
                UserId = userId.ToString(),
                Language = Language.Default,
                Theme = Theme.Default,
                ReceiveEmail = true,
                ReceiveNotify = true,
                UpdatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.UserConfigs.InsertOneAsync(userConfig);

            // Generate tokens
            var accessToken = _jwtService.GenerateAccessToken(account);
            var refreshToken = _jwtService.GenerateRefreshToken();

            // Create auth session
            var authSession = new AuthSession
            {
                SessionId = Guid.NewGuid(),
                AccountId = account.AccountId,
                RefreshToken = refreshToken,
                DeviceInfo = registerDto.DeviceInfo ?? "Unknown",
                IpAddress = registerDto.IpAddress ?? "Unknown",
                Location = registerDto.Location ?? "Unknown",
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow,
                LastUsedAt = DateTime.UtcNow
            };

            await _mongoDbContext.AuthSessions.InsertOneAsync(authSession);

            // Send verification email
            var verificationCode = await CreateVerificationCodeAsync(registerDto.Email, "EmailVerification");
            await _emailService.SendVerificationEmailAsync(registerDto.Email, verificationCode.Code);

            return new Messenger
            {
                Code = 200,
                Flag = true,
                Status = "Account created successfully. Please check your email for verification code."
            };
        }

        public async Task<Messenger> VerifyEmailAsync(VerifyEmailDto verifyEmailDto)
        {
            var verificationCode = await GetValidVerificationCodeAsync(
                verifyEmailDto.Email, 
                verifyEmailDto.VerificationCode, 
                "EmailVerification");

            if (verificationCode == null)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Invalid or expired verification code"
                };

            var account = await _accountRepository.GetByEmailAsync(verifyEmailDto.Email);
            if (account == null)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Account not found"
                };

            // Mark email as verified
            await _accountRepository.UpdateAsync(account.AccountId, acc => acc.IsEmailVerified = true);

            // Mark verification code as used
            var update = Builders<Data.Mongo.Entities.VerificationCode>.Update.Set(v => v.IsUsed, true);
            await _mongoDbContext.VerificationCodes.UpdateOneAsync(
                v => v.VerificationId == verificationCode.VerificationId,
                update);

            // Get user details for welcome email
            var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
            if (user != null)
            {
                // Send welcome email
                await _emailService.SendWelcomeEmailAsync(account.Email, user.FullName);
            }

            return new Messenger
            {
                Code = 200,
                Flag = true,
                Status = "Email verified successfully"
            };
        }

        public async Task<Messenger> ResendVerificationCodeAsync(ResendVerificationDto resendDto)
        {
            var account = await _accountRepository.GetByEmailAsync(resendDto.Email);
            if (account == null)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Account not found"
                };

            if (account.IsEmailVerified)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Email is already verified"
                };

            var verificationCode = await CreateVerificationCodeAsync(resendDto.Email, "EmailVerification");
            await _emailService.SendVerificationEmailAsync(resendDto.Email, verificationCode.Code);

            return new Messenger
            {
                Code = 200,
                Flag = true,
                Status = "Verification code sent successfully"
            };
        }

        public async Task<Messenger> ForgotPasswordAsync(ForgotPasswordDto forgotPasswordDto)
        {
            var account = await _accountRepository.GetByEmailAsync(forgotPasswordDto.Email);
            if (account == null)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Account not found"
                };

            var verificationCode = await CreateVerificationCodeAsync(forgotPasswordDto.Email, "PasswordReset");
            await _emailService.SendPasswordResetEmailAsync(forgotPasswordDto.Email, verificationCode.Code);

            return new Messenger
            {
                Code = 200,
                Flag = true,
                Status = "Password reset code sent successfully"
            };
        }

        public async Task<Messenger> ResetPasswordAsync(ResetPasswordDto resetPasswordDto)
        {
            var verificationCode = await GetValidVerificationCodeAsync(
                resetPasswordDto.Email, 
                resetPasswordDto.VerificationCode, 
                "PasswordReset");

            if (verificationCode == null)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Invalid or expired verification code"
                };

            var account = await _accountRepository.GetByEmailAsync(resetPasswordDto.Email);
            if (account == null)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Account not found"
                };

            // Update password
            await _accountRepository.UpdateAsync(account.AccountId, acc =>
            {
                acc.PasswordHash = BCrypt.Net.BCrypt.HashPassword(resetPasswordDto.NewPassword);
            });

            // Mark verification code as used
            var update = Builders<Data.Mongo.Entities.VerificationCode>.Update.Set(v => v.IsUsed, true);
            await _mongoDbContext.VerificationCodes.UpdateOneAsync(
                v => v.VerificationId == verificationCode.VerificationId,
                update);

            // Invalidate all sessions
            await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == account.AccountId);

            // Send email notification
            var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
            if (user != null)
            {
                await _emailService.SendPasswordChangeNotificationAsync(account.Email, user.FullName, true);
            }

            return new Messenger
            {
                Code = 200,
                Flag = true,
                Status = "Password reset successfully"
            };
        }

        public async Task<AuthResponseDto> LoginAsync(LoginAccountDto loginDto)
        {
            var account = await _accountRepository.GetByUsernameOrEmailAsync(loginDto.Username);
            if (account == null)
                throw new Exception("Invalid username or password");

            if (!BCrypt.Net.BCrypt.Verify(loginDto.Password, account.PasswordHash))
                throw new Exception("Invalid username or password");

            if (!account.IsActive)
                throw new Exception("Account is not active");

            if (!account.IsEmailVerified)
                throw new Exception("Email is not verified. Please verify your email first.");

            // Delete all existing sessions for this account
            await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == account.AccountId);

            // Generate tokens
            var accessToken = _jwtService.GenerateAccessToken(account);
            var refreshToken = _jwtService.GenerateRefreshToken();

            // Create new auth session
            var authSession = new AuthSession
            {
                SessionId = Guid.NewGuid(),
                AccountId = account.AccountId,
                RefreshToken = refreshToken,
                DeviceInfo = loginDto.DeviceInfo ?? "Unknown",
                IpAddress = loginDto.IpAddress ?? "Unknown",
                Location = loginDto.Location ?? "Unknown",
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow,
                LastUsedAt = DateTime.UtcNow
            };

            await _mongoDbContext.AuthSessions.InsertOneAsync(authSession);

            // Update account with last login info
            await _accountRepository.UpdateAsync(account.AccountId, a => 
            {
                a.LastLogin = DateTime.UtcNow;
                a.LastLoginDevice = loginDto.DeviceInfo ?? "Unknown";
                a.LastLoginIP = loginDto.IpAddress;
                a.LastLoginLocation = loginDto.Location;
                a.IsOnline = true;
                a.LastActiveAt = DateTime.UtcNow;
            });

            // Get user info
            var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
            var userConfig = user != null ?
                await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync() :
                null;

            var authResponse = new AuthResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                Account = new AccountResponseDto
                {
                    AccountId = account.AccountId,
                    UserId = user.UserId,
                    Username = account.Username,
                    Email = account.Email,
                    Phone = user?.Phone,
                    Role = account.Role,
                    Gender = user?.Gender ?? Gender.Male,
                    Avatar = user?.AvatarUrl,
                    IsActive = account.IsActive,
                    IsOnline = account.IsOnline,
                    IsEmailVerified = account.IsEmailVerified,
                    CreatedAt = account.CreatedAt,
                    LastLogin = account.LastLogin,
                    LastActiveAt =  account.LastActiveAt,
                    LastLoginDevice =  account.LastLoginDevice,
                    LastLoginIP = account.LastLoginIP,
                    LastLoginLocation = account.LastLoginLocation,
                    UserConfig = user != null ? new UserConfigDto
                    {
                        Language = userConfig.Language,
                        Theme = userConfig.Theme,
                        ReceiveEmail = userConfig.ReceiveEmail,
                        ReceiveNotify = userConfig.ReceiveNotify
                    } : null,
                    CurrentSession = authSession != null ? new AuthSessionDto
                    {
                        DeviceInfo = authSession.DeviceInfo,
                        IpAddress = authSession.IpAddress,
                        Location = authSession.Location,
                        LastUsedAt = authSession.LastUsedAt,
                        ExpiresAt = authSession.ExpiresAt
                    } : null,
                    Categories = user?.Categories ?? new List<Category>(),
                }
            };

            // Notify status change through SignalR
            await _signalRService.NotifyAccountStatusChangeAsync(account.AccountId.ToString(), true);

            return authResponse;
        }

        public async Task<AccountResponseDto> GetAccountByIdAsync(Guid accountId)
        {
            var account = await _accountRepository.GetByIdAsync(accountId);
            if (account == null)
                throw new Exception("Account not found");

            // Get user info using AccountId
            var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
            
            // Get user config using UserId
            var userConfig = user != null ? 
                await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync() : 
                null;
            
            // Get active session
            var activeSession = await _mongoDbContext.AuthSessions.Find(s => s.AccountId == accountId && s.IsActive).FirstOrDefaultAsync();

            // Get user categories
            var userCategories = user?.Categories ?? new List<Category>();

            return new AccountResponseDto
            {
                AccountId = account.AccountId,
                UserId = user.UserId,
                Username = account.Username,
                Email = account.Email,
                Phone = user?.Phone,
                Role = account.Role,
                Gender = user?.Gender ?? Gender.Male,
                Avatar = user?.AvatarUrl,
                IsActive = account.IsActive,
                IsEmailVerified = account.IsEmailVerified,
                CreatedAt = account.CreatedAt,
                LastLogin = account.LastLogin,
                IsOnline = account.IsOnline,
                LastActiveAt = account.LastActiveAt,
                LastLoginDevice = account.LastLoginDevice,
                LastLoginIP = account.LastLoginIP,
                LastLoginLocation = account.LastLoginLocation,
                UserConfig = userConfig != null ? new UserConfigDto
                {
                    Language = userConfig.Language,
                    Theme = userConfig.Theme,
                    ReceiveEmail = userConfig.ReceiveEmail,
                    ReceiveNotify = userConfig.ReceiveNotify
                } : null,
                CurrentSession = activeSession != null ? new AuthSessionDto
                {
                    DeviceInfo = activeSession.DeviceInfo,
                    IpAddress = activeSession.IpAddress,
                    Location = activeSession.Location,
                    LastUsedAt = activeSession.LastUsedAt,
                    ExpiresAt = activeSession.ExpiresAt
                } : null,
                Categories = userCategories
            };
        }

        public async Task<AccountResponseDto> UpdateAccountAsync(Guid accountId, UpdateProfileDto updateDto)
        {
            var account = await _accountRepository.GetByIdAsync(accountId);
            if (account == null)
                throw new Exception("Account not found");

            await _accountRepository.UpdateAsync(accountId, acc =>
            {
                if (updateDto.Username != null)
                    acc.Username = updateDto.Username;
                if (updateDto.Email != null)
                    acc.Email = updateDto.Email;
                if (!string.IsNullOrEmpty(updateDto.Password))
                {
                    acc.PasswordHash = BCrypt.Net.BCrypt.HashPassword(updateDto.Password);
                }
                if (updateDto.Role.HasValue)
                    acc.Role = updateDto.Role.Value;
            });

            // Get user info using AccountId
            var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
            
            if (user != null)
            {
                var updateUser = Builders<User>.Update;
                var updateFields = new List<UpdateDefinition<User>>();

                if (updateDto.FullName != null)
                    updateFields.Add(updateUser.Set(u => u.FullName, updateDto.FullName));
                if (updateDto.Phone != null)
                    updateFields.Add(updateUser.Set(u => u.Phone, updateDto.Phone));
                if (updateDto.Email != null)
                    updateFields.Add(updateUser.Set(u => u.Email, updateDto.Email));
                if (updateDto.Gender.HasValue)
                    updateFields.Add(updateUser.Set(u => u.Gender, updateDto.Gender.Value));
                if (updateDto.DateOfBirth.HasValue)
                    updateFields.Add(updateUser.Set(u => u.Dob, updateDto.DateOfBirth.Value));
                if (updateDto.Location != null)
                    updateFields.Add(updateUser.Set(u => u.Location, updateDto.Location));

                if (updateFields.Any())
                {
                    var combinedUpdate = updateUser.Combine(updateFields);
                    await _mongoDbContext.Users.UpdateOneAsync(u => u.UserId == user.UserId, combinedUpdate);
                }
            }
            
            // Get user config using UserId
            var userConfig = user != null ? 
                await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync() : 
                null;
            
            // Get active session
            var activeSession = await _mongoDbContext.AuthSessions.Find(s => s.AccountId == accountId && s.IsActive).FirstOrDefaultAsync();

            var updatedAccount = new AccountResponseDto
            {
                AccountId = account.AccountId,
                UserId = user.UserId,
                Username = account.Username,
                Email = account.Email,
                Phone = user?.Phone,
                Role = account.Role,
                Gender = user?.Gender ?? Gender.Male,
                Avatar = user?.AvatarUrl,
                IsActive = account.IsActive,
                IsEmailVerified = account.IsEmailVerified,
                CreatedAt = account.CreatedAt,
                LastLogin = account.LastLogin,
                IsOnline = account.IsOnline,
                LastActiveAt = account.LastActiveAt,
                LastLoginDevice = account.LastLoginDevice,
                LastLoginIP = account.LastLoginIP,
                LastLoginLocation = account.LastLoginLocation,
                UserConfig = userConfig != null ? new UserConfigDto
                {
                    Language = userConfig.Language,
                    Theme = userConfig.Theme,
                    ReceiveEmail = userConfig.ReceiveEmail,
                    ReceiveNotify = userConfig.ReceiveNotify
                } : null,
                CurrentSession = activeSession != null ? new AuthSessionDto
                {
                    DeviceInfo = activeSession.DeviceInfo,
                    IpAddress = activeSession.IpAddress,
                    Location = activeSession.Location,
                    LastUsedAt = activeSession.LastUsedAt,
                    ExpiresAt = activeSession.ExpiresAt
                } : null,
                Categories = user?.Categories ?? new List<Category>()
            };

            // Notify account update through SignalR
            await _signalRService.NotifyAccountUpdateAsync(accountId.ToString(), updatedAccount);

            return updatedAccount;
        }

        public async Task<bool> ChangePasswordAsync(Guid accountId, ChangePasswordDto changePasswordDto)
        {
            var account = await _accountRepository.GetByIdAsync(accountId);
            if (account == null)
                throw new Exception("Account not found");

            if (!BCrypt.Net.BCrypt.Verify(changePasswordDto.CurrentPassword, account.PasswordHash))
                throw new Exception("Current password is incorrect");

            var result = await _accountRepository.UpdateAsync(accountId, acc =>
            {
                acc.PasswordHash = BCrypt.Net.BCrypt.HashPassword(changePasswordDto.NewPassword);
            });

            if (result)
            {
                // Get user details for email notification
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    await _emailService.SendPasswordChangeNotificationAsync(account.Email, user.FullName, false);
                }
            }

            return result;
        }

        public async Task<bool> DeactivateAccountAsync(Guid accountId)
        {
            return await _accountRepository.UpdateAsync(accountId, acc => acc.IsActive = false);
        }

        public async Task<bool> ActivateAccountAsync(Guid accountId)
        {
            return await _accountRepository.UpdateAsync(accountId, acc => acc.IsActive = true);
        }

        public async Task<bool> LogoutAsync(Guid accountId)
        {
            // Update account status
            await _accountRepository.UpdateAsync(accountId, acc => 
            {
                acc.IsOnline = false;
                acc.LastActiveAt = DateTime.UtcNow;
            });

            // Delete all active sessions for this account
            await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == accountId);

            // Notify status change through SignalR
            await _signalRService.NotifyAccountStatusChangeAsync(accountId.ToString(), false);

            return true;
        }

        public async Task<AuthResponseDto> RefreshTokenAsync(string refreshToken)
        {
            var session = await _jwtService.GetSessionByRefreshTokenAsync(refreshToken);
            if (session == null)
                throw new Exception("Invalid refresh token");

            var account = await _accountRepository.GetByIdAsync(session.AccountId);
            if (account == null)
                throw new Exception("Account not found");

            if (!account.IsActive)
                throw new Exception("Account is not active");

            // Generate new tokens
            var accessToken = _jwtService.GenerateAccessToken(account);
            var newRefreshToken = _jwtService.GenerateRefreshToken();

            // Update session
            session.RefreshToken = newRefreshToken;
            session.LastUsedAt = DateTime.UtcNow;
            await _mongoDbContext.AuthSessions.ReplaceOneAsync(x => x.SessionId == session.SessionId, session);

            return new AuthResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = newRefreshToken,
                Account = new AccountResponseDto
                {
                    AccountId = account.AccountId,
                    Username = account.Username,
                    Email = account.Email,
                    Role = account.Role,
                    IsActive = account.IsActive,
                    IsEmailVerified = account.IsEmailVerified,
                    CreatedAt = account.CreatedAt,
                    LastLogin = account.LastLogin
                }
            };
        }

        public async Task<Messenger> CreateAdminAsync(RegisterAccountDto registerDto)
        {
            // Check if username or email already exists
            var existingAccount = await _accountRepository.GetByUsernameOrEmailAsync(registerDto.Username);
            if (existingAccount != null)
                return new Messenger
                {
                    Code = 400,
                    Flag = false,
                    Status = "Username or email already exists"
                };

            // Create Account entity first
            var accountId = Guid.NewGuid();
            var account = new Account
            {
                AccountId = accountId,
                Username = registerDto.Username,
                Email = registerDto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                Role = Role.Admin,
                IsActive = true,
                IsEmailVerified = false,
                CreatedAt = DateTime.UtcNow,
                LastLogin = DateTime.UtcNow
            };

            await _accountRepository.CreateAsync(account);

            // Create User entity with a different ID
            var userId = Guid.NewGuid();
            var user = new User
            {
                UserId = userId,
                AccountId = accountId.ToString(),
                FullName = registerDto.FullName,
                Email = registerDto.Email,
                Phone = registerDto?.Phone,
                Gender = registerDto.Gender,
                AvatarUrl = GetDefaultAvatar(registerDto.Gender),
                CreatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.Users.InsertOneAsync(user);

            // Create default user config
            var userConfig = new UserConfig
            {
                UserConfigId = Guid.NewGuid(),
                UserId = userId.ToString(), // Use userId instead of accountId
                Language = Language.Default,
                Theme = Theme.Default,
                ReceiveEmail = true,
                ReceiveNotify = true,
                UpdatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.UserConfigs.InsertOneAsync(userConfig);

            // Generate tokens
            var accessToken = _jwtService.GenerateAccessToken(account);
            var refreshToken = _jwtService.GenerateRefreshToken();

            // Create auth session
            var authSession = new AuthSession
            {
                SessionId = Guid.NewGuid(),
                AccountId = account.AccountId,
                RefreshToken = refreshToken,
                DeviceInfo = registerDto.DeviceInfo,
                IpAddress = registerDto.IpAddress,
                Location = registerDto.Location,
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddDays(7),
                CreatedAt = DateTime.UtcNow,
                LastUsedAt = DateTime.UtcNow
            };

            await _mongoDbContext.AuthSessions.InsertOneAsync(authSession);

            return new Messenger
            {
                Code = 200,
                Flag = true,
                Status = "Admin created successfully"
            };
        }

        private async Task<PaginatedResponseDto<AccountResponseDto>> GetPaginatedAccountsAsync(
            IMongoCollection<Account> collection,
            FilterDefinition<Account> filter,
            int page,
            int pageSize)
        {
            var totalItems = await collection.CountDocumentsAsync(filter);
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            var skip = (page - 1) * pageSize;

            var accounts = await collection
                .Find(filter)
                .Skip(skip)
                .Limit(pageSize)
                .ToListAsync();

            var accountDtos = new List<AccountResponseDto>();
            foreach (var account in accounts)
            {
                // Get user info using AccountId
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                
                // Get user config using UserId
                var userConfig = user != null ? 
                    await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync() : 
                    null;
                
                // Get active session
                var activeSession = await _mongoDbContext.AuthSessions.Find(s => s.AccountId == account.AccountId && s.IsActive).FirstOrDefaultAsync();

                accountDtos.Add(new AccountResponseDto
                {
                    AccountId = account.AccountId,
                    Username = account.Username,
                    Email = account.Email,
                    Phone = user?.Phone,
                    Role = account.Role,
                    Gender = user?.Gender ?? Gender.Male,
                    Avatar = user?.AvatarUrl,
                    IsActive = account.IsActive,
                    IsEmailVerified = account.IsEmailVerified,
                    CreatedAt = account.CreatedAt,
                    LastLogin = account.LastLogin,
                    IsOnline = account.IsOnline,
                    LastActiveAt = account.LastActiveAt,
                    LastLoginDevice = account.LastLoginDevice,
                    LastLoginIP = account.LastLoginIP,
                    LastLoginLocation = account.LastLoginLocation,
                    UserConfig = userConfig != null ? new UserConfigDto
                    {
                        Language = userConfig.Language,
                        Theme = userConfig.Theme,
                        ReceiveEmail = userConfig.ReceiveEmail,
                        ReceiveNotify = userConfig.ReceiveNotify
                    } : null,
                    CurrentSession = activeSession != null ? new AuthSessionDto
                    {
                        DeviceInfo = activeSession.DeviceInfo,
                        IpAddress = activeSession.IpAddress,
                        Location = activeSession.Location,
                        LastUsedAt = activeSession.LastUsedAt,
                        ExpiresAt = activeSession.ExpiresAt
                    } : null,
                    Categories = user?.Categories ?? new List<Category>()
                });
            }

            return new PaginatedResponseDto<AccountResponseDto>
            {
                Items = accountDtos,
                TotalItems = (int)totalItems,
                TotalPages = totalPages,
                CurrentPage = page,
                HasNextPage = page < totalPages,
                HasPreviousPage = page > 1
            };
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllAccountsAsync(int page, int pageSize)
        {
            return await GetPaginatedAccountsAsync(_mongoDbContext.Accounts, Builders<Account>.Filter.Empty, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllAdminsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.Admin);
            return await GetPaginatedAccountsAsync(_mongoDbContext.Accounts, filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllUsersAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.Customer);
            return await GetPaginatedAccountsAsync(_mongoDbContext.Accounts, filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllEventManagersAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.EventManager);
            return await GetPaginatedAccountsAsync(_mongoDbContext.Accounts, filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllCollaboratorsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.Collaborator);
            return await GetPaginatedAccountsAsync(_mongoDbContext.Accounts, filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllBlockedUsersAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsActive, false);
            return await GetPaginatedAccountsAsync(_mongoDbContext.Accounts, filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllInactiveAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsActive, false);
            return await GetPaginatedAccountsAsync(_mongoDbContext.Accounts, filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllOnlineAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsOnline, true);
            return await GetPaginatedAccountsAsync(_mongoDbContext.Accounts, filter, page, pageSize);
        }

        public async Task<PaginatedResponseDto<AccountResponseDto>> GetAllOfflineAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsOnline, false);
            return await GetPaginatedAccountsAsync(_mongoDbContext.Accounts, filter, page, pageSize);
        }

        public async Task<UserConfigDto> GetUserConfigAsync(Guid accountId)
        {
            var userConfig = await _mongoDbContext.UserConfigs
                .Find(c => c.UserId == accountId.ToString())
                .FirstOrDefaultAsync();

            if (userConfig == null)
                throw new Exception("User config not found");

            return new UserConfigDto
            {
                Language = userConfig.Language,
                Theme = userConfig.Theme,
                ReceiveEmail = userConfig.ReceiveEmail,
                ReceiveNotify = userConfig.ReceiveNotify
            };
        }

        public async Task<bool> UpdateUserConfigAsync(Guid accountId, UserConfigDto configDto)
        {
            var update = Builders<UserConfig>.Update
                .Set(c => c.Language, configDto.Language)
                .Set(c => c.Theme, configDto.Theme)
                .Set(c => c.ReceiveEmail, configDto.ReceiveEmail)
                .Set(c => c.ReceiveNotify, configDto.ReceiveNotify)
                .Set(c => c.UpdatedAt, DateTime.UtcNow);

            var result = await _mongoDbContext.UserConfigs
                .UpdateOneAsync(c => c.UserId == accountId.ToString(), update);

            return result.ModifiedCount > 0;
        }
    }
} 