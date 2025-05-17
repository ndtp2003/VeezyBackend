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

        public AccountService(
            IAccountRepository accountRepository, 
            IJwtService jwtService, 
            IEmailService emailService,
            MongoDbContext mongoDbContext)
        {
            _accountRepository = accountRepository;
            _jwtService = jwtService;
            _emailService = emailService;
            _mongoDbContext = mongoDbContext;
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

        private async Task<(bool canUseEmail, string? errorMessage)> CanUseEmailForRegistrationAsync(string email)
        {
            var existingAccount = await _accountRepository.GetByEmailAsync(email);
            if (existingAccount == null)
                return (true, null);

            // If email is verified, it cannot be used
            if (existingAccount.IsEmailVerified)
                return (false, "Email is already registered and verified");

            // Check if there are any pending verification codes
            var pendingVerification = await _mongoDbContext.VerificationCodes
                .Find(v => v.Email == email && 
                          v.Type == "EmailVerification" && 
                          !v.IsUsed && 
                          v.ExpiresAt > DateTime.UtcNow)
                .FirstOrDefaultAsync();

            // If there's a pending verification code that hasn't expired (within 15 minutes)
            if (pendingVerification != null)
            {
                var timeLeft = pendingVerification.ExpiresAt - DateTime.UtcNow;
                var minutesLeft = Math.Ceiling(timeLeft.TotalMinutes);
                return (false, $"A verification code has already been sent to this email. Please check your inbox or wait {minutesLeft} minutes to request a new code.");
            }

            // If account exists but verification code has expired or been used
            // Delete the old account and its related data to allow re-registration
            await _accountRepository.DeleteAsync(existingAccount.AccountId);
            await _mongoDbContext.Users.DeleteOneAsync(u => u.AccountId == existingAccount.AccountId.ToString());
            await _mongoDbContext.UserConfigs.DeleteOneAsync(c => c.UserId == existingAccount.AccountId.ToString());
            await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == existingAccount.AccountId);
            
            // Delete all verification codes for this email
            await _mongoDbContext.VerificationCodes.DeleteManyAsync(v => v.Email == email);

            return (true, null);
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterAccountDto registerDto)
        {
            // Check if username already exists
            var existingUsername = await _accountRepository.GetByUsernameAsync(registerDto.Username);
            if (existingUsername != null)
                throw new Exception("Username already exists");

            // Check if email can be used
            var (canUseEmail, errorMessage) = await CanUseEmailForRegistrationAsync(registerDto.Email);
            if (!canUseEmail)
                throw new Exception(errorMessage);

            // Validate role
            if (registerDto.Role != Role.Customer && registerDto.Role != Role.EventManager)
                throw new Exception("Invalid role");

            // Create account
            var account = new Account
            {
                AccountId = Guid.NewGuid(),
                Username = registerDto.Username,
                Email = registerDto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                Role = registerDto.Role,
                IsActive = true,
                IsEmailVerified = false,
                FaceEmbedding = null,
                IsOnline = false,
                LastActiveAt = DateTime.UtcNow,
                LastLoginDevice = registerDto.DeviceInfo ?? "Unknown",
                LastLoginIP = registerDto.IpAddress,
                LastLoginLocation = registerDto.Location,
                CurrentTokenId = null,
                CreatedAt = DateTime.UtcNow,
                LastLogin = DateTime.UtcNow
            };

            await _accountRepository.CreateAsync(account);

            // Create user
            var user = new User
            {
                UserId = Guid.NewGuid(),
                AccountId = account.AccountId.ToString(),
                FullName = registerDto.FullName,
                Email = registerDto.Email,
                Phone = registerDto.Phone,
                Gender = registerDto.Gender,
                Dob = registerDto.DateOfBirth,
                AvatarUrl = GetDefaultAvatar(registerDto.Gender),
                CreatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.Users.InsertOneAsync(user);

            // Create user config
            var userConfig = new UserConfig
            {
                UserConfigId = Guid.NewGuid(),
                UserId = user.UserId.ToString(),
                Language = Language.Vie,
                Theme = Theme.Light,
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

            return new AuthResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                Account = new AccountResponseDto
                {
                    AccountId = account.AccountId,
                    UserId = user.UserId,
                    Username = account.Username,
                    Email = account.Email,
                    Phone = user.Phone,
                    Role = account.Role,
                    Gender = user.Gender,
                    Avatar = user.AvatarUrl,
                    IsActive = account.IsActive,
                    IsEmailVerified = account.IsEmailVerified,
                    CreatedAt = account.CreatedAt,
                    LastLogin = account.LastLogin,
                    UserConfig = new UserConfigDto
                    {
                        Language = userConfig.Language,
                        Theme = userConfig.Theme,
                        ReceiveEmail = userConfig.ReceiveEmail,
                        ReceiveNotify = userConfig.ReceiveNotify
                    },
                    CurrentSession = new AuthSessionDto
                    {
                        DeviceInfo = authSession.DeviceInfo,
                        IpAddress = authSession.IpAddress,
                        Location = authSession.Location,
                        LastUsedAt = authSession.LastUsedAt,
                        ExpiresAt = authSession.ExpiresAt
                    }
                }
            };
        }

        public async Task<bool> VerifyEmailAsync(VerifyEmailDto verifyEmailDto)
        {
            var verificationCode = await GetValidVerificationCodeAsync(
                verifyEmailDto.Email, 
                verifyEmailDto.VerificationCode, 
                "EmailVerification");

            if (verificationCode == null)
                throw new Exception("Invalid or expired verification code. Please request a new code.");

            var account = await _accountRepository.GetByEmailAsync(verifyEmailDto.Email);
            if (account == null)
                throw new Exception("Account not found");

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

            return true;
        }

        public async Task<bool> ResendVerificationCodeAsync(ResendVerificationDto resendDto)
        {
            var account = await _accountRepository.GetByEmailAsync(resendDto.Email);
            if (account == null)
                throw new Exception("Account not found");

            if (account.IsEmailVerified)
                throw new Exception("Email is already verified");

            // Check for existing verification code
            var existingCode = await _mongoDbContext.VerificationCodes
                .Find(v => v.Email == resendDto.Email && 
                          v.Type == "EmailVerification" && 
                          !v.IsUsed && 
                          v.ExpiresAt > DateTime.UtcNow)
                .FirstOrDefaultAsync();

            if (existingCode != null)
            {
                var timeLeft = existingCode.ExpiresAt - DateTime.UtcNow;
                var minutesLeft = Math.Ceiling(timeLeft.TotalMinutes);
                throw new Exception($"A valid verification code already exists. Please wait {minutesLeft} minutes before requesting a new code.");
            }

            // Create and send new verification code
            var verificationCode = await CreateVerificationCodeAsync(resendDto.Email, "EmailVerification");
            await _emailService.SendVerificationEmailAsync(resendDto.Email, verificationCode.Code);

            return true;
        }

        public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto forgotPasswordDto)
        {
            var account = await _accountRepository.GetByEmailAsync(forgotPasswordDto.Email);
            if (account == null)
                throw new Exception("Account not found");

            var verificationCode = await CreateVerificationCodeAsync(forgotPasswordDto.Email, "PasswordReset");
            await _emailService.SendPasswordResetEmailAsync(forgotPasswordDto.Email, verificationCode.Code);

            return true;
        }

        public async Task<bool> ResetPasswordAsync(ResetPasswordDto resetPasswordDto)
        {
            var verificationCode = await GetValidVerificationCodeAsync(
                resetPasswordDto.Email, 
                resetPasswordDto.VerificationCode, 
                "PasswordReset");

            if (verificationCode == null)
                throw new Exception("Invalid or expired verification code");

            var account = await _accountRepository.GetByEmailAsync(resetPasswordDto.Email);
            if (account == null)
                throw new Exception("Account not found");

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

            return true;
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

            return new AuthResponseDto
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

        public async Task<AccountResponseDto> UpdateAccountAsync(Guid accountId, RegisterAccountDto updateDto)
        {
            var account = await _accountRepository.GetByIdAsync(accountId);
            if (account == null)
                throw new Exception("Account not found");

            await _accountRepository.UpdateAsync(accountId, acc =>
            {
                acc.Username = updateDto.Username;
                acc.Email = updateDto.Email;
            });

            return new AccountResponseDto
            {
                AccountId = account.AccountId,
                Username = account.Username,
                Email = account.Email,
                Role = account.Role,
                IsActive = account.IsActive,
                IsEmailVerified = account.IsEmailVerified,
                CreatedAt = account.CreatedAt,
                LastLogin = account.LastLogin
            };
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

        public async Task<AuthResponseDto> CreateAdminAsync(RegisterAccountDto registerDto)
        {
            // Check if username already exists
            var existingUsername = await _accountRepository.GetByUsernameAsync(registerDto.Username);
            if (existingUsername != null)
                throw new Exception("Username already exists");

            // Check if email can be used
            var (canUseEmail, errorMessage) = await CanUseEmailForRegistrationAsync(registerDto.Email);
            if (!canUseEmail)
                throw new Exception(errorMessage);

            // Create account
            var account = new Account
            {
                AccountId = Guid.NewGuid(),
                Username = registerDto.Username,
                Email = registerDto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                Role = Role.Admin,
                IsActive = true,
                IsEmailVerified = true,
                FaceEmbedding = null,
                IsOnline = false,
                LastActiveAt = DateTime.UtcNow,
                LastLoginDevice = registerDto.DeviceInfo ?? "Unknown",
                LastLoginIP = registerDto.IpAddress,
                LastLoginLocation = registerDto.Location,
                CurrentTokenId = null,
                CreatedAt = DateTime.UtcNow,
                LastLogin = DateTime.UtcNow
            };

            await _accountRepository.CreateAsync(account);

            // Create user
            var user = new User
            {
                UserId = Guid.NewGuid(),
                AccountId = account.AccountId.ToString(),
                FullName = registerDto.FullName,
                Phone = registerDto.Phone,
                Gender = registerDto.Gender,
                Dob = registerDto.DateOfBirth,
                AvatarUrl = GetDefaultAvatar(registerDto.Gender),
                CreatedAt = DateTime.UtcNow
            };

            await _mongoDbContext.Users.InsertOneAsync(user);

            // Create user config
            var userConfig = new UserConfig
            {
                UserConfigId = Guid.NewGuid(),
                UserId = user.UserId.ToString(),
                Language = Language.Vie,
                Theme = Theme.Light,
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

            return new AuthResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                Account = new AccountResponseDto
                {
                    AccountId = account.AccountId,
                    UserId = user.UserId,
                    Username = account.Username,
                    Email = account.Email,
                    Phone = user.Phone,
                    Role = account.Role,
                    Gender = user.Gender,
                    Avatar = user.AvatarUrl,
                    IsActive = account.IsActive,
                    IsEmailVerified = account.IsEmailVerified,
                    CreatedAt = account.CreatedAt,
                    LastLogin = account.LastLogin,
                    UserConfig = new UserConfigDto
                    {
                        Language = userConfig.Language,
                        Theme = userConfig.Theme,
                        ReceiveEmail = userConfig.ReceiveEmail,
                        ReceiveNotify = userConfig.ReceiveNotify
                    },
                    CurrentSession = new AuthSessionDto
                    {
                        DeviceInfo = authSession.DeviceInfo,
                        IpAddress = authSession.IpAddress,
                        Location = authSession.Location,
                        LastUsedAt = authSession.LastUsedAt,
                        ExpiresAt = authSession.ExpiresAt
                    }
                }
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