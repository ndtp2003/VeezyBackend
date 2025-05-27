using Data.Mongo;
using Data.Mongo.Entities;
using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;
using IdentityService.Application.Common;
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

        public async Task<ApiResponse<AuthResponseDto>> RegisterAsync(RegisterAccountDto registerDto)
        {
            try
            {
                // Check if username already exists
                var existingUsername = await _accountRepository.GetByUsernameAsync(registerDto.Username);
                if (existingUsername != null)
                    return ApiResponse<AuthResponseDto>.Fail(400, "Username already exists");

                // Check if email can be used
                var (canUseEmail, errorMessage) = await CanUseEmailForRegistrationAsync(registerDto.Email);
                if (!canUseEmail)
                    return ApiResponse<AuthResponseDto>.Fail(400, errorMessage!);

                // Validate role
                if (registerDto.Role != Role.Customer && registerDto.Role != Role.EventManager)
                    return ApiResponse<AuthResponseDto>.Fail(400, "Invalid role");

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
                        Phone = user.Phone,
                        Role = account.Role,
                        Gender = user.Gender,
                        Avatar = user.AvatarUrl,
                        IsActive = account.IsActive,
                        IsEmailVerified = account.IsEmailVerified,
                        CreatedAt = account.CreatedAt,
                        LastLogin = account.LastLogin,
                        IsOnline = account.IsOnline,
                        LastActiveAt = account.LastActiveAt,
                        LastLoginDevice = account.LastLoginDevice,
                        LastLoginIP = account.LastLoginIP,
                        LastLoginLocation = account.LastLoginLocation,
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

                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred during registration. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> VerifyEmailAsync(VerifyEmailDto verifyEmailDto)
        {
            try
            {
                var verificationCode = await GetValidVerificationCodeAsync(
                    verifyEmailDto.Email, 
                    verifyEmailDto.VerificationCode, 
                    "EmailVerification");

                if (verificationCode == null)
                    return ApiResponse<bool>.Fail(400, "Invalid or expired verification code. Please request a new code.");

                var account = await _accountRepository.GetByEmailAsync(verifyEmailDto.Email);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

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

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred during email verification. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> ResendVerificationAsync(ResendVerificationDto resendDto)
        {
            try
            {
                var account = await _accountRepository.GetByEmailAsync(resendDto.Email);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                if (account.IsEmailVerified)
                    return ApiResponse<bool>.Fail(400, "Email is already verified");

                var verificationCode = await CreateVerificationCodeAsync(resendDto.Email, "EmailVerification");
                await _emailService.SendVerificationEmailAsync(resendDto.Email, verificationCode.Code);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while sending verification code. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> ForgotPasswordAsync(ForgotPasswordDto forgotPasswordDto)
        {
            try
            {
                var account = await _accountRepository.GetByEmailAsync(forgotPasswordDto.Email);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                var verificationCode = await CreateVerificationCodeAsync(forgotPasswordDto.Email, "PasswordReset");
                await _emailService.SendPasswordResetEmailAsync(forgotPasswordDto.Email, verificationCode.Code);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while processing password reset request. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> ResetPasswordAsync(ResetPasswordDto resetPasswordDto)
        {
            try
            {
                var verificationCode = await GetValidVerificationCodeAsync(
                    resetPasswordDto.Email, 
                    resetPasswordDto.VerificationCode, 
                    "PasswordReset");

                if (verificationCode == null)
                    return ApiResponse<bool>.Fail(400, "Invalid or expired verification code. Please request a new code.");

                var account = await _accountRepository.GetByEmailAsync(resetPasswordDto.Email);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                // Update password
                var passwordHash = BCrypt.Net.BCrypt.HashPassword(resetPasswordDto.NewPassword);
                await _accountRepository.UpdateAsync(account.AccountId, acc => acc.PasswordHash = passwordHash);

                // Mark verification code as used
                var update = Builders<Data.Mongo.Entities.VerificationCode>.Update.Set(v => v.IsUsed, true);
                await _mongoDbContext.VerificationCodes.UpdateOneAsync(
                    v => v.VerificationId == verificationCode.VerificationId,
                    update);

                // Invalidate all existing sessions
                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == account.AccountId);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while resetting password. Please try again.");
            }
        }

        public async Task<ApiResponse<AuthResponseDto>> LoginAsync(LoginAccountDto loginDto)
        {
            try
            {
                var account = await _accountRepository.GetByUsernameAsync(loginDto.Username);
                if (account == null)
                    return ApiResponse<AuthResponseDto>.Fail(404, "Account not found");

                if (!account.IsActive)
                    return ApiResponse<AuthResponseDto>.Fail(403, "Account is deactivated");

                if (!BCrypt.Net.BCrypt.Verify(loginDto.Password, account.PasswordHash))
                    return ApiResponse<AuthResponseDto>.Fail(401, "Invalid password");

                // Update last login info
                account.LastLogin = DateTime.UtcNow;
                account.IsOnline = true;
                account.LastActiveAt = DateTime.UtcNow;
                account.LastLoginDevice = loginDto.DeviceInfo ?? "Unknown";
                account.LastLoginIP = loginDto.IpAddress;
                account.LastLoginLocation = loginDto.Location;

                await _accountRepository.UpdateAsync(account.AccountId, acc => 
                {
                    acc.LastLogin = account.LastLogin;
                    acc.IsOnline = account.IsOnline;
                    acc.LastActiveAt = account.LastActiveAt;
                    acc.LastLoginDevice = account.LastLoginDevice;
                    acc.LastLoginIP = account.LastLoginIP;
                    acc.LastLoginLocation = account.LastLoginLocation;
                });

                // Generate tokens
                var accessToken = _jwtService.GenerateAccessToken(account);
                var refreshToken = _jwtService.GenerateRefreshToken();

                // Create auth session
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

                // Get user details
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<AuthResponseDto>.Fail(404, "User details not found");

                // Get user config
                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();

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
                        Phone = user.Phone,
                        Role = account.Role,
                        Gender = user.Gender,
                        Avatar = user.AvatarUrl,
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

                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred during login. Please try again.");
            }
        }

        public async Task<ApiResponse<AccountResponseDto>> GetAccountByIdAsync(Guid accountId)
        {
            try
            {
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<AccountResponseDto>.Fail(404, "Account not found");

                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<AccountResponseDto>.Fail(404, "User details not found");

                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                var currentSession = await _mongoDbContext.AuthSessions
                    .Find(s => s.AccountId == account.AccountId && s.IsActive)
                    .SortByDescending(s => s.LastUsedAt)
                    .FirstOrDefaultAsync();

                var accountResponse = new AccountResponseDto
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
                    CurrentSession = currentSession != null ? new AuthSessionDto
                    {
                        DeviceInfo = currentSession.DeviceInfo,
                        IpAddress = currentSession.IpAddress,
                        Location = currentSession.Location,
                        LastUsedAt = currentSession.LastUsedAt,
                        ExpiresAt = currentSession.ExpiresAt
                    } : null
                };

                return ApiResponse<AccountResponseDto>.Success(accountResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AccountResponseDto>.Fail(500, "An error occurred while retrieving account details. Please try again.");
            }
        }

        public async Task<ApiResponse<AccountResponseDto>> UpdateAccountAsync(Guid accountId, UpdateAccountDto updateDto)
        {
            try
            {
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<AccountResponseDto>.Fail(404, "Account not found");

                // Check if username is already taken by another account
                var existingUsername = await _accountRepository.GetByUsernameAsync(updateDto.Username);
                if (existingUsername != null && existingUsername.AccountId != accountId)
                    return ApiResponse<AccountResponseDto>.Fail(400, "Username is already taken");

                // Check if email is already taken by another account
                var existingEmail = await _accountRepository.GetByEmailAsync(updateDto.Email);
                if (existingEmail != null && existingEmail.AccountId != accountId)
                    return ApiResponse<AccountResponseDto>.Fail(400, "Email is already taken");

                // Update account
                account.Username = updateDto.Username;
                account.Email = updateDto.Email;
                await _accountRepository.UpdateAsync(accountId, acc => 
                {
                    acc.Username = updateDto.Username;
                    acc.Email = updateDto.Email;
                });

                // Update user
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    user.FullName = updateDto.FullName;
                    user.Phone = updateDto.Phone;
                    user.Dob = updateDto.DateOfBirth;

                    var update = Builders<User>.Update
                        .Set(u => u.FullName, updateDto.FullName)
                        .Set(u => u.Phone, updateDto.Phone)
                        .Set(u => u.Dob, updateDto.DateOfBirth);

                    await _mongoDbContext.Users.UpdateOneAsync(u => u.UserId == user.UserId, update);
                }

                // Get updated account details
                var updatedAccount = await GetAccountByIdAsync(accountId);
                return updatedAccount;
            }
            catch (Exception ex)
            {
                return ApiResponse<AccountResponseDto>.Fail(500, "An error occurred while updating account. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> ChangePasswordAsync(Guid accountId, ChangePasswordDto changePasswordDto)
        {
            try
            {
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                if (!BCrypt.Net.BCrypt.Verify(changePasswordDto.CurrentPassword, account.PasswordHash))
                    return ApiResponse<bool>.Fail(401, "Current password is incorrect");

                var passwordHash = BCrypt.Net.BCrypt.HashPassword(changePasswordDto.NewPassword);
                await _accountRepository.UpdateAsync(accountId, acc => acc.PasswordHash = passwordHash);

                // Invalidate all existing sessions
                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == accountId);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while changing password. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> DeactivateAccountAsync(Guid accountId)
        {
            try
            {
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                if (!account.IsActive)
                    return ApiResponse<bool>.Fail(400, "Account is already deactivated");

                await _accountRepository.UpdateAsync(accountId, acc => acc.IsActive = false);

                // Invalidate all existing sessions
                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == accountId);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while deactivating account. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> ActivateAccountAsync(Guid accountId)
        {
            try
            {
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                if (account.IsActive)
                    return ApiResponse<bool>.Fail(400, "Account is already active");

                await _accountRepository.UpdateAsync(accountId, acc => acc.IsActive = true);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while activating account. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> LogoutAsync(Guid accountId)
        {
            try
            {
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                // Update account status
                account.IsOnline = false;
                account.LastActiveAt = DateTime.UtcNow;
                await _accountRepository.UpdateAsync(accountId, acc => 
                {
                    acc.IsOnline = false;
                    acc.LastActiveAt = DateTime.UtcNow;
                });

                // Invalidate all sessions
                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == accountId);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while logging out. Please try again.");
            }
        }

        public async Task<ApiResponse<AuthResponseDto>> RefreshTokenAsync(string refreshToken)
        {
            try
            {
                var session = await _mongoDbContext.AuthSessions
                    .Find(s => s.RefreshToken == refreshToken && s.IsActive && s.ExpiresAt > DateTime.UtcNow)
                    .FirstOrDefaultAsync();

                if (session == null)
                    return ApiResponse<AuthResponseDto>.Fail(401, "Invalid or expired refresh token");

                var account = await _accountRepository.GetByIdAsync(session.AccountId);
                if (account == null)
                    return ApiResponse<AuthResponseDto>.Fail(404, "Account not found");

                if (!account.IsActive)
                    return ApiResponse<AuthResponseDto>.Fail(403, "Account is deactivated");

                // Generate new tokens
                var accessToken = _jwtService.GenerateAccessToken(account);
                var newRefreshToken = _jwtService.GenerateRefreshToken();

                // Update session
                session.RefreshToken = newRefreshToken;
                session.LastUsedAt = DateTime.UtcNow;
                session.ExpiresAt = DateTime.UtcNow.AddDays(7);

                var update = Builders<AuthSession>.Update
                    .Set(s => s.RefreshToken, newRefreshToken)
                    .Set(s => s.LastUsedAt, DateTime.UtcNow)
                    .Set(s => s.ExpiresAt, DateTime.UtcNow.AddDays(7));

                await _mongoDbContext.AuthSessions.UpdateOneAsync(s => s.SessionId == session.SessionId, update);

                // Get user details
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<AuthResponseDto>.Fail(404, "User details not found");

                // Get user config
                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();

                var authResponse = new AuthResponseDto
                {
                    AccessToken = accessToken,
                    RefreshToken = newRefreshToken,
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
                        CurrentSession = new AuthSessionDto
                        {
                            DeviceInfo = session.DeviceInfo,
                            IpAddress = session.IpAddress,
                            Location = session.Location,
                            LastUsedAt = session.LastUsedAt,
                            ExpiresAt = session.ExpiresAt
                        }
                    }
                };

                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred while refreshing token. Please try again.");
            }
        }

        public async Task<ApiResponse<AuthResponseDto>> CreateAdminAsync(RegisterAccountDto registerDto)
        {
            try
            {
                // Check if username already exists
                var existingUsername = await _accountRepository.GetByUsernameAsync(registerDto.Username);
                if (existingUsername != null)
                    return ApiResponse<AuthResponseDto>.Fail(400, "Username already exists");

                // Check if email can be used
                var (canUseEmail, errorMessage) = await CanUseEmailForRegistrationAsync(registerDto.Email);
                if (!canUseEmail)
                    return ApiResponse<AuthResponseDto>.Fail(400, errorMessage!);

                // Create account
                var account = new Account
                {
                    AccountId = Guid.NewGuid(),
                    Username = registerDto.Username,
                    Email = registerDto.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                    Role = Role.Admin,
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
                        Phone = user.Phone,
                        Role = account.Role,
                        Gender = user.Gender,
                        Avatar = user.AvatarUrl,
                        IsActive = account.IsActive,
                        IsEmailVerified = account.IsEmailVerified,
                        CreatedAt = account.CreatedAt,
                        LastLogin = account.LastLogin,
                        IsOnline = account.IsOnline,
                        LastActiveAt = account.LastActiveAt,
                        LastLoginDevice = account.LastLoginDevice,
                        LastLoginIP = account.LastLoginIP,
                        LastLoginLocation = account.LastLoginLocation,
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

                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred while creating admin account. Please try again.");
            }
        }

        private async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetPaginatedAccountsAsync(
            FilterDefinition<Account> filter,
            int page,
            int pageSize)
        {
            try
            {
                var totalCount = await _mongoDbContext.Accounts.CountDocumentsAsync(filter);
                var accounts = await _mongoDbContext.Accounts
                    .Find(filter)
                    .Skip((page - 1) * pageSize)
                    .Limit(pageSize)
                    .ToListAsync();

                var accountDtos = new List<AccountResponseDto>();

                foreach (var account in accounts)
                {
                    var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                    if (user == null) continue;

                    var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                    var currentSession = await _mongoDbContext.AuthSessions
                        .Find(s => s.AccountId == account.AccountId && s.IsActive)
                        .SortByDescending(s => s.LastUsedAt)
                        .FirstOrDefaultAsync();

                    var accountDto = new AccountResponseDto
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
                        CurrentSession = currentSession != null ? new AuthSessionDto
                        {
                            DeviceInfo = currentSession.DeviceInfo,
                            IpAddress = currentSession.IpAddress,
                            Location = currentSession.Location,
                            LastUsedAt = currentSession.LastUsedAt,
                            ExpiresAt = currentSession.ExpiresAt
                        } : null
                    };

                    accountDtos.Add(accountDto);
                }

                var paginatedResponse = new PaginatedResponseDto<AccountResponseDto>
                {
                    Items = accountDtos,
                    TotalCount = totalCount,
                    Page = page,
                    PageSize = pageSize,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                };

                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(paginatedResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving accounts. Please try again.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Empty;
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllAdminsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.Admin);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllUsersAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.Customer);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllEventManagersAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.EventManager);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllCollaboratorsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.Role, Role.Collaborator);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllBlockedUsersAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsActive, false);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllInactiveAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsActive, false);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllOnlineAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsOnline, true);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllOfflineAccountsAsync(int page, int pageSize)
        {
            var filter = Builders<Account>.Filter.Eq(a => a.IsOnline, false);
            return await GetPaginatedAccountsAsync(filter, page, pageSize);
        }
    }
} 