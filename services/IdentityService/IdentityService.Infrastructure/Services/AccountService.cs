using Data.Mongo;
using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Requests;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;
using IdentityService.Application.Interfaces;
using IdentityService.Application.Mappings;
using SharedPref.Enums;
using BCrypt.Net;
using MongoDB.Driver;
using NotificationService.Application.Interfaces;

namespace IdentityService.Infrastructure.Services
{
    public class AccountService : IAccountService
    {
        private readonly IAccountRepository _accountRepository;
        private readonly IVerificationCodeRepository _verificationCodeRepository;
        private readonly IJwtService _jwtService;
        private readonly IEmailService _emailService;
        private readonly MongoDbContext _mongoDbContext;
        private readonly IAdminNotificationService _adminNotificationService;

        public AccountService(
            IAccountRepository accountRepository,
            IVerificationCodeRepository verificationCodeRepository,
            IJwtService jwtService, 
            IEmailService emailService,
            MongoDbContext mongoDbContext,
            IAdminNotificationService adminNotificationService)
        {
            _accountRepository = accountRepository;
            _verificationCodeRepository = verificationCodeRepository;
            _jwtService = jwtService;
            _emailService = emailService;
            _mongoDbContext = mongoDbContext;
            _adminNotificationService = adminNotificationService;
        }

        private string GetDefaultAvatar(Gender gender)
        {
            return gender switch
            {
                Gender.Male => "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/70105f1a-a136-43dd-b847-6d6278b646db.png",
                Gender.Female => "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/eb0aca1f-4f71-46d4-90ee-e2b86a4c819f.jpg",
                Gender.Unknow => "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/eb0aca1f-4f71-46d4-90ee-e2b86a4c819f.jpg",
                Gender.Orther => "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/eb0aca1f-4f71-46d4-90ee-e2b86a4c819f.jpg",
                _ => throw new ArgumentException("Invalid gender")
            };
        }

        private async Task<(bool canUseEmail, string? errorMessage, Account? existingUnverifiedAccount, int? minutesLeft)> CanUseEmailForRegistrationAsync(string email)
        {
            // First, check if there's any verified account with this email (case-insensitive)
            var verifiedAccount = await _accountRepository.GetVerifiedAccountByEmailIgnoreCaseAsync(email);
            if (verifiedAccount != null)
                return (false, "Email is already registered and verified", null, null);

            // Then check for exact email match (for unverified accounts)
            var existingAccount = await _accountRepository.GetByEmailAsync(email);
            if (existingAccount == null)
                return (true, null, null, null);

            // If email is verified, it cannot be used
            if (existingAccount.IsEmailVerified)
                return (false, "Email is already registered and verified", null, null);

            // Check if there are any pending verification codes
            var pendingVerification = await _verificationCodeRepository.GetPendingVerificationCodeAsync(email, "EmailVerification");

            // If there's a pending verification code that hasn't expired (within 15 minutes)
            if (pendingVerification != null)
            {
                var timeLeft = pendingVerification.ExpiresAt - DateTime.UtcNow;
                var minutesLeft = (int)Math.Ceiling(timeLeft.TotalMinutes);
                return (false, $"A verification code has already been sent to this email. Please check your inbox or wait {minutesLeft} minutes to request a new code.", existingAccount, minutesLeft);
            }

            // If account exists but verification code has expired or been used
            // Return the existing account for update instead of deleting
            return (true, null, existingAccount, null);
        }

        public async Task<ApiResponse<AuthResponseDto>> RegisterAsync(RegisterAccountDto registerDto)
        {
            try
            {
                var validationErrors = ValidationUtils.ValidateRegistration(
                    registerDto.Username, 
                    registerDto.Email, 
                    registerDto.Password, 
                    registerDto.FullName, 
                    registerDto.Phone, 
                    registerDto.DateOfBirth);

                if (validationErrors.Any())
                    return ApiResponse<AuthResponseDto>.Fail(400, string.Join("; ", validationErrors));

                var existingUsername = await _accountRepository.GetByUsernameAsync(registerDto.Username);
                if (existingUsername != null)
                    return ApiResponse<AuthResponseDto>.Fail(400, "Username already exists");

                var (canUseEmail, errorMessage, existingUnverifiedAccount, minutesLeft) = await CanUseEmailForRegistrationAsync(registerDto.Email);
                if (!canUseEmail)
                {
                    if (minutesLeft.HasValue && existingUnverifiedAccount != null)
                    {
                        var errorMessageWithData = $"{errorMessage}|REDIRECT_TO_VERIFY|{registerDto.Email}|{minutesLeft.Value}";
                        return ApiResponse<AuthResponseDto>.Fail(409, errorMessageWithData);
                    }
                    return ApiResponse<AuthResponseDto>.Fail(400, errorMessage!);
                }

                Account? account;
                User user;
                UserConfig userConfig;

                if (existingUnverifiedAccount != null)
                {
                    await _verificationCodeRepository.DeleteVerificationCodesByEmailAsync(registerDto.Email);
                    await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == existingUnverifiedAccount.AccountId);

                    await _accountRepository.UpdateAsync(existingUnverifiedAccount.AccountId, acc =>
                    {
                        acc.Username = registerDto.Username;
                        acc.PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password);
                        acc.Role = registerDto.Role;
                        acc.LastActiveAt = DateTime.UtcNow;
                        acc.LastLoginDevice = registerDto.DeviceInfo ?? "Unknown";
                        acc.LastLoginIP = registerDto.IpAddress;
                        acc.LastLoginLocation = registerDto.Location;
                        acc.LastLogin = DateTime.UtcNow;
                    });

                    account = await _accountRepository.GetByIdAsync(existingUnverifiedAccount!.AccountId);
                    if (account == null)
                        return ApiResponse<AuthResponseDto>.Fail(500, "Failed to update account");

                    var existingUser = await _mongoDbContext.Users.Find(u => u.AccountId == existingUnverifiedAccount.AccountId.ToString()).FirstOrDefaultAsync();
                    if (existingUser != null)
                    {
                        var updateDefinition = Builders<User>.Update
                            .Set(u => u.FullName, registerDto.FullName)
                            .Set(u => u.Phone, registerDto.Phone)
                            .Set(u => u.Gender, registerDto.Gender)
                            .Set(u => u.Dob, registerDto.DateOfBirth)
                            .Set(u => u.AvatarUrl, GetDefaultAvatar(registerDto.Gender));

                        await _mongoDbContext.Users.UpdateOneAsync(u => u.UserId == existingUser.UserId, updateDefinition);
                        
                        user = await _mongoDbContext.Users.Find(u => u.UserId == existingUser.UserId).FirstOrDefaultAsync();
                        if (user == null)
                            return ApiResponse<AuthResponseDto>.Fail(500, "Failed to update user information");
                    }
                    else
                    {
                        user = new User
                        {
                            UserId = Guid.NewGuid(),
                            AccountId = account!.AccountId.ToString(),
                            FullName = registerDto.FullName,
                            Email = registerDto.Email,
                            Phone = registerDto.Phone,
                            Gender = registerDto.Gender,
                            Dob = registerDto.DateOfBirth,
                            AvatarUrl = GetDefaultAvatar(registerDto.Gender),
                            CreatedAt = DateTime.UtcNow
                        };
                        await _mongoDbContext.Users.InsertOneAsync(user);
                    }

                    var existingUserConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                    if (existingUserConfig != null)
                    {
                        userConfig = existingUserConfig;
                    }
                    else
                    {
                        userConfig = new UserConfig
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
                    }
                }
                else
                {
                    account = new Account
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

                    user = new User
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

                    userConfig = new UserConfig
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
                }

                var accessToken = _jwtService.GenerateAccessToken(account);
                var refreshToken = _jwtService.GenerateRefreshToken();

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

                var verificationCode = await _verificationCodeRepository.CreateVerificationCodeAsync(registerDto.Email, "EmailVerification");
                await _emailService.SendVerificationEmailAsync(registerDto.Email, verificationCode.Code);

                var authResponse = IdentityMappingProfile.MapToAuthResponseDto(accessToken, refreshToken, account, user, userConfig);
                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                }
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred during registration. Please try again.");
            }
        }

        public async Task<ApiResponse<AuthResponseDto>> RegisterWithFaceAsync(RegisterAccountWithFaceDto registerDto)
        {
            try
            {
                var validationErrors = ValidationUtils.ValidateRegistration(
                    registerDto.Username, 
                    registerDto.Email, 
                    registerDto.Password, 
                    registerDto.FullName, 
                    registerDto.Phone, 
                    registerDto.DateOfBirth);

                if (validationErrors.Any())
                    return ApiResponse<AuthResponseDto>.Fail(400, string.Join("; ", validationErrors));

                var existingUsername = await _accountRepository.GetByUsernameAsync(registerDto.Username);
                if (existingUsername != null)
                    return ApiResponse<AuthResponseDto>.Fail(400, "Username already exists");

                var (canUseEmail, errorMessage, existingUnverifiedAccount, minutesLeft) = await CanUseEmailForRegistrationAsync(registerDto.Email);
                if (!canUseEmail)
                {
                    if (minutesLeft.HasValue && existingUnverifiedAccount != null)
                    {
                        var errorMessageWithData = $"{errorMessage}|REDIRECT_TO_VERIFY|{registerDto.Email}|{minutesLeft.Value}";
                        return ApiResponse<AuthResponseDto>.Fail(409, errorMessageWithData);
                    }
                    return ApiResponse<AuthResponseDto>.Fail(400, errorMessage!);
                }

                if (registerDto.Role != Role.Customer && registerDto.Role != Role.EventManager)
                    return ApiResponse<AuthResponseDto>.Fail(400, "Invalid role");

                Account? account;
                User user;
                UserConfig userConfig;

                if (existingUnverifiedAccount != null)
                {
                    await _verificationCodeRepository.DeleteVerificationCodesByEmailAsync(registerDto.Email);
                    await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == existingUnverifiedAccount.AccountId);

                    await _accountRepository.UpdateAsync(existingUnverifiedAccount.AccountId, acc =>
                    {
                        acc.Username = registerDto.Username;
                        acc.PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password);
                        acc.Role = registerDto.Role;
                        acc.FaceEmbedding = registerDto.FaceEmbedding;
                        acc.LastActiveAt = DateTime.UtcNow;
                        acc.LastLoginDevice = registerDto.DeviceInfo ?? "Unknown";
                        acc.LastLoginIP = registerDto.IpAddress;
                        acc.LastLoginLocation = registerDto.Location;
                        acc.LastLogin = DateTime.UtcNow;
                    });

                    account = await _accountRepository.GetByIdAsync(existingUnverifiedAccount!.AccountId);
                    if (account == null)
                        return ApiResponse<AuthResponseDto>.Fail(500, "Failed to update account");

                    var existingUser = await _mongoDbContext.Users.Find(u => u.AccountId == existingUnverifiedAccount.AccountId.ToString()).FirstOrDefaultAsync();
                    if (existingUser != null)
                    {
                        var updateDefinition = Builders<User>.Update
                            .Set(u => u.FullName, registerDto.FullName)
                            .Set(u => u.Phone, registerDto.Phone)
                            .Set(u => u.Gender, registerDto.Gender)
                            .Set(u => u.Dob, registerDto.DateOfBirth)
                            .Set(u => u.AvatarUrl, GetDefaultAvatar(registerDto.Gender));

                        await _mongoDbContext.Users.UpdateOneAsync(u => u.UserId == existingUser.UserId, updateDefinition);
                        
                        user = await _mongoDbContext.Users.Find(u => u.UserId == existingUser.UserId).FirstOrDefaultAsync();
                        if (user == null)
                            return ApiResponse<AuthResponseDto>.Fail(500, "Failed to update user information");
                    }
                    else
                    {
                        user = new User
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
                    }

                    var existingUserConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                    if (existingUserConfig != null)
                    {
                        userConfig = existingUserConfig;
                    }
                    else
                    {
                        userConfig = new UserConfig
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
                    }
                }
                else
                {
                    account = new Account
                    {
                        AccountId = Guid.NewGuid(),
                        Username = registerDto.Username,
                        Email = registerDto.Email,
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                        Role = registerDto.Role,
                        IsActive = true,
                        IsEmailVerified = false,
                        FaceEmbedding = registerDto.FaceEmbedding,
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

                    user = new User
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

                    userConfig = new UserConfig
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
                }

                var accessToken = _jwtService.GenerateAccessToken(account);
                var refreshToken = _jwtService.GenerateRefreshToken();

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

                var verificationCode = await _verificationCodeRepository.CreateVerificationCodeAsync(registerDto.Email, "EmailVerification");
                await _emailService.SendVerificationEmailAsync(registerDto.Email, verificationCode.Code);

                var authResponse = IdentityMappingProfile.MapToAuthResponseDto(accessToken, refreshToken, account, user, userConfig);
                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                }
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred during registration. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> VerifyEmailAsync(VerifyEmailDto verifyEmailDto)
        {
            try
            {
                var verificationCode = await _verificationCodeRepository.GetValidVerificationCodeAsync(
                    verifyEmailDto.Email, 
                    verifyEmailDto.VerificationCode, 
                    "EmailVerification");

                if (verificationCode == null)
                    return ApiResponse<bool>.Fail(400, "Invalid or expired verification code. Please request a new code.");

                // Try exact match first, then case-insensitive search
                var account = await _accountRepository.GetByEmailAsync(verifyEmailDto.Email);
                if (account == null)
                {
                    // Try case-insensitive search for verified accounts
                    account = await _accountRepository.GetVerifiedAccountByEmailIgnoreCaseAsync(verifyEmailDto.Email);
                    if (account == null)
                        return ApiResponse<bool>.Fail(404, "Account not found");
                }

                await _accountRepository.UpdateAsync(account.AccountId, acc =>
                {
                    acc.IsEmailVerified = true;
                    acc.LastActiveAt = DateTime.UtcNow;
                });

                await _verificationCodeRepository.MarkVerificationCodeAsUsedAsync(verificationCode.VerificationId);

                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    await _emailService.SendWelcomeEmailAsync(account.Email, user.FullName);
                }

                if (user != null)
                {
                    var noti = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = user.UserId.ToString(),
                        NotificationTitle = "Welcome to Vezzy",
                        NotificationMessage = "Your account has been successfully created.",
                        NotificationType = NotificationType.Welcome,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _mongoDbContext.Notifications.InsertOneAsync(noti);

                    if (account.Role == Role.Customer || account.Role == Role.EventManager)
                    {
                        await _adminNotificationService.CreateAdminNotificationAsync(
                            "New user verified",
                            $"User {user.FullName} ({account.Email}) has successfully verified their email and completed registration.",
                            AdminNotificationType.NewUser,
                            account.AccountId.ToString(),
                            AdminNotificationTargetType.User.ToString(),
                            account.AccountId.ToString()
                        );
                    }
                }
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred during email verification. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> ResendVerificationCodeAsync(ResendVerificationDto resendDto)
        {
            try
            {
                // Try exact match first, then case-insensitive search
                var account = await _accountRepository.GetByEmailAsync(resendDto.Email);
                if (account == null)
                {
                    // Try case-insensitive search for verified accounts
                    account = await _accountRepository.GetVerifiedAccountByEmailIgnoreCaseAsync(resendDto.Email);
                    if (account == null)
                        return ApiResponse<bool>.Fail(404, "Account not found");
                }

                if (account.IsEmailVerified)
                    return ApiResponse<bool>.Fail(400, "Email is already verified");

                var existingCode = await _verificationCodeRepository.GetPendingVerificationCodeAsync(resendDto.Email, "EmailVerification");

                if (existingCode != null)
                {
                    var timeLeft = existingCode.ExpiresAt - DateTime.UtcNow;
                    var minutesLeft = Math.Ceiling(timeLeft.TotalMinutes);
                    return ApiResponse<bool>.Fail(400, $"A valid verification code already exists. Please wait {minutesLeft} minutes before requesting a new code.");
                }

                var verificationCode = await _verificationCodeRepository.CreateVerificationCodeAsync(resendDto.Email, "EmailVerification");
                await _emailService.SendVerificationEmailAsync(resendDto.Email, verificationCode.Code);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while resending verification code. Please try again.");
            }
        }

        public async Task<ApiResponse<bool>> ForgotPasswordAsync(ForgotPasswordDto forgotPasswordDto)
        {
            try
            {
                // Try exact match first, then case-insensitive search
                var account = await _accountRepository.GetByEmailAsync(forgotPasswordDto.Email);
                if (account == null)
                {
                    // Try case-insensitive search for verified accounts
                    account = await _accountRepository.GetVerifiedAccountByEmailIgnoreCaseAsync(forgotPasswordDto.Email);
                    if (account == null)
                        return ApiResponse<bool>.Fail(404, "Account not found");
                }

                var verificationCode = await _verificationCodeRepository.CreateVerificationCodeAsync(forgotPasswordDto.Email, "PasswordReset");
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
                var passwordValidation = ValidationUtils.ValidatePassword(resetPasswordDto.NewPassword);
                if (!passwordValidation.IsValid)
                    return ApiResponse<bool>.Fail(400, passwordValidation.ErrorMessage!);

                var verificationCode = await _verificationCodeRepository.GetValidVerificationCodeAsync(
                    resetPasswordDto.Email, 
                    resetPasswordDto.VerificationCode, 
                    "PasswordReset");

                if (verificationCode == null)
                    return ApiResponse<bool>.Fail(400, "Invalid or expired verification code");

                // Try exact match first, then case-insensitive search
                var account = await _accountRepository.GetByEmailAsync(resetPasswordDto.Email);
                if (account == null)
                {
                    // Try case-insensitive search for verified accounts
                    account = await _accountRepository.GetVerifiedAccountByEmailIgnoreCaseAsync(resetPasswordDto.Email);
                    if (account == null)
                        return ApiResponse<bool>.Fail(404, "Account not found");
                }

                await _accountRepository.UpdateAsync(account.AccountId, acc =>
                {
                    acc.PasswordHash = BCrypt.Net.BCrypt.HashPassword(resetPasswordDto.NewPassword);
                });

                await _verificationCodeRepository.MarkVerificationCodeAsUsedAsync(verificationCode.VerificationId);

                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == account.AccountId);

                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    await _emailService.SendPasswordChangeNotificationAsync(account.Email, user.FullName, true);
                }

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
                var account = await _accountRepository.GetByUsernameOrEmailAsync(loginDto.Username);
                if (account == null)
                {
                    return ApiResponse<AuthResponseDto>.Fail(401, "Invalid username or password");
                }

                var passwordValid = BCrypt.Net.BCrypt.Verify(loginDto.Password, account.PasswordHash);
                if (!passwordValid)
                {
                    return ApiResponse<AuthResponseDto>.Fail(401, "Invalid username or password");
                }

                if (!account.IsActive)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Account is not active");
                }

                if (!account.IsEmailVerified)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Email is not verified. Please verify your email first.");
                }

                if (account.Role == Role.Collaborator)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Collaborators can't login here. Please use mobile application");
                }
                
                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == account.AccountId);

                var accessToken = _jwtService.GenerateAccessToken(account);
                var refreshToken = _jwtService.GenerateRefreshToken();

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

                await _accountRepository.UpdateAsync(account.AccountId, a => 
                {
                    a.LastLogin = DateTime.UtcNow;
                    a.LastLoginDevice = loginDto.DeviceInfo ?? "Unknown";
                    a.LastLoginIP = loginDto.IpAddress;
                    a.LastLoginLocation = loginDto.Location;
                    a.IsOnline = true;
                    a.LastActiveAt = DateTime.UtcNow;
                });

                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user == null)
                {
                    return ApiResponse<AuthResponseDto>.Fail(404, "User profile not found");
                }

                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                if (userConfig == null)
                {
                    userConfig = new UserConfig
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
                }

                var authResponse = IdentityMappingProfile.MapToAuthResponseDto(accessToken, refreshToken, account, user, userConfig);
                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, $"DEBUG ERROR: {ex.Message} | INNER: {ex.InnerException?.Message}");
            }
        }

        public async Task<ApiResponse<AuthResponseDto>> LoginMobileAsync(LoginAccountDto loginDto)
        {
            try
            {
                var account = await _accountRepository.GetByUsernameOrEmailAsync(loginDto.Username);
                if (account == null)
                {
                    return ApiResponse<AuthResponseDto>.Fail(401, "Invalid username or password");
                }

                var passwordValid = BCrypt.Net.BCrypt.Verify(loginDto.Password, account.PasswordHash);
                if (!passwordValid)
                {
                    return ApiResponse<AuthResponseDto>.Fail(401, "Invalid username or password");
                }

                if (!account.IsActive)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Account is not active");
                }

                if (!account.IsEmailVerified)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Email is not verified. Please verify your email first.");
                }
                if (account.Role != Role.Collaborator)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Please login on website.");
                }
                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == account.AccountId);

                var accessToken = _jwtService.GenerateAccessToken(account);
                var refreshToken = _jwtService.GenerateRefreshToken();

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

                await _accountRepository.UpdateAsync(account.AccountId, a =>
                {
                    a.LastLogin = DateTime.UtcNow;
                    a.LastLoginDevice = loginDto.DeviceInfo ?? "Unknown";
                    a.LastLoginIP = loginDto.IpAddress;
                    a.LastLoginLocation = loginDto.Location;
                    a.IsOnline = true;
                    a.LastActiveAt = DateTime.UtcNow;
                });

                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user == null)
                {
                    return ApiResponse<AuthResponseDto>.Fail(404, "User profile not found");
                }

                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                if (userConfig == null)
                {
                    userConfig = new UserConfig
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
                }
                var authResponse = IdentityMappingProfile.MapToAuthResponseDto(accessToken, refreshToken, account, user, userConfig);
                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred during login. Please try again.");
            }
        }

        public async Task<ApiResponse<AuthResponseDto>> LoginByFaceIdAsync(string userId, string? deviceInfo = null, string? ipAddress = null, string? location = null)
        {
            try
            {
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == userId).FirstOrDefaultAsync();
                if (user == null)
                {
                    return ApiResponse<AuthResponseDto>.Fail(404, "User not found");
                }

                var account = await _accountRepository.GetByIdAsync(Guid.Parse(userId));
                if (account == null)
                {
                    return ApiResponse<AuthResponseDto>.Fail(404, "Account not found");
                }

                if (!account.IsActive)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Account is not active");
                }

                if (!account.IsEmailVerified)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Email is not verified. Please verify your email first.");
                }
                if (account.Role == Role.Collaborator)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Collaborators can't login here. Please use mobile application");
                }
                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == account.AccountId);

                var accessToken = _jwtService.GenerateAccessToken(account);
                var refreshToken = _jwtService.GenerateRefreshToken();

                var authSession = new AuthSession
                {
                    SessionId = Guid.NewGuid(),
                    AccountId = account.AccountId,
                    RefreshToken = refreshToken,
                    DeviceInfo = deviceInfo ?? "Face Recognition",
                    IpAddress = ipAddress ?? "Unknown",
                    Location = location ?? "Unknown",
                    IsActive = true,
                    ExpiresAt = DateTime.UtcNow.AddDays(7),
                    CreatedAt = DateTime.UtcNow,
                    LastUsedAt = DateTime.UtcNow
                };

                await _mongoDbContext.AuthSessions.InsertOneAsync(authSession);

                await _accountRepository.UpdateAsync(account.AccountId, a => 
                {
                    a.LastLogin = DateTime.UtcNow;
                    a.LastLoginDevice = deviceInfo ?? "Face Recognition";
                    a.LastLoginIP = ipAddress;
                    a.LastLoginLocation = location;
                    a.IsOnline = true;
                    a.LastActiveAt = DateTime.UtcNow;
                });

                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                if (userConfig == null)
                {
                    userConfig = new UserConfig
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
                }
                var authResponse = IdentityMappingProfile.MapToAuthResponseDto(accessToken, refreshToken, account, user, userConfig);
                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred during face login. Please try again.");
            }
        }
        public async Task<ApiResponse<AuthResponseDto>> LoginByFaceIdMobileAsync(string userId, string? deviceInfo = null, string? ipAddress = null, string? location = null)
        {
            try
            {
                var user = await _mongoDbContext.Users.Find(u => u.AccountId == userId).FirstOrDefaultAsync();
                if (user == null)
                {
                    return ApiResponse<AuthResponseDto>.Fail(404, "User not found");
                }

                var account = await _accountRepository.GetByIdAsync(Guid.Parse(userId));
                if (account == null)
                {
                    return ApiResponse<AuthResponseDto>.Fail(404, "Account not found");
                }

                if (!account.IsActive)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Account is not active");
                }

                if (!account.IsEmailVerified)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Email is not verified. Please verify your email first.");
                }
                if (account.Role != Role.Collaborator)
                {
                    return ApiResponse<AuthResponseDto>.Fail(403, "Please login on website.");
                }
                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == account.AccountId);

                var accessToken = _jwtService.GenerateAccessToken(account);
                var refreshToken = _jwtService.GenerateRefreshToken();

                var authSession = new AuthSession
                {
                    SessionId = Guid.NewGuid(),
                    AccountId = account.AccountId,
                    RefreshToken = refreshToken,
                    DeviceInfo = deviceInfo ?? "Face Recognition",
                    IpAddress = ipAddress ?? "Unknown",
                    Location = location ?? "Unknown",
                    IsActive = true,
                    ExpiresAt = DateTime.UtcNow.AddDays(7),
                    CreatedAt = DateTime.UtcNow,
                    LastUsedAt = DateTime.UtcNow
                };

                await _mongoDbContext.AuthSessions.InsertOneAsync(authSession);

                await _accountRepository.UpdateAsync(account.AccountId, a =>
                {
                    a.LastLogin = DateTime.UtcNow;
                    a.LastLoginDevice = deviceInfo ?? "Face Recognition";
                    a.LastLoginIP = ipAddress;
                    a.LastLoginLocation = location;
                    a.IsOnline = true;
                    a.LastActiveAt = DateTime.UtcNow;
                });

                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                if (userConfig == null)
                {
                    userConfig = new UserConfig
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
                }
                var authResponse = IdentityMappingProfile.MapToAuthResponseDto(accessToken, refreshToken, account, user, userConfig);
                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred during face login. Please try again.");
            }
        }

        public async Task<ApiResponse<AccountResponseDto>> GetAccountByIdAsync(Guid accountId)
        {
            try
            {
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<AccountResponseDto>.Fail(404, "Account not found");

                var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<AccountResponseDto>.Fail(404, "User profile not found");

                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                if (userConfig == null)
                    return ApiResponse<AccountResponseDto>.Fail(404, "User Config profile not found");
                var accountResponse = IdentityMappingProfile.MapToResponseDto(account, user, userConfig);
                return ApiResponse<AccountResponseDto>.Success(accountResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AccountResponseDto>.Fail(500, "An error occurred while retrieving account information.");
            }
        }

        public async Task<ApiResponse<AccountResponseDto>> UpdateAccountAsync(Guid accountId, UpdateProfileDto updateDto)
        {
            try
            {
                var validationErrors = ValidationUtils.ValidateProfileUpdate(
                    updateDto.Email, 
                    updateDto.FullName, 
                    updateDto.Phone, 
                    updateDto.Dob);

                if (validationErrors.Any())
                    return ApiResponse<AccountResponseDto>.Fail(400, string.Join("; ", validationErrors));

                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<AccountResponseDto>.Fail(404, "Account not found");
                var existingEmail = await _accountRepository.GetByEmailAsync(updateDto.Email);
                if (existingEmail != null && existingEmail.AccountId != accountId)
                    return ApiResponse<AccountResponseDto>.Fail(400, "Email already exists");

                await _accountRepository.UpdateAsync(accountId, acc =>
                {
                    acc.Email = updateDto.Email;
                });

                var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    var userUpdate = Builders<User>.Update
                        .Set(u => u.FullName, updateDto.FullName)
                        .Set(u => u.Email, updateDto.Email)
                        .Set(u => u.Phone, updateDto.Phone)
                        .Set(u => u.Gender, updateDto.Gender)
                        .Set(u => u.Dob, updateDto.Dob)
                        .Set(u => u.Location, updateDto.Location);
                        //.Set(u => u.AvatarUrl, updateDto.AvatarUrl);

                    await _mongoDbContext.Users.UpdateOneAsync(u => u.UserId == user.UserId, userUpdate);
                }

                var updatedAccount = await _accountRepository.GetByIdAsync(accountId);
                var updatedUser = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();

                if (updatedAccount == null || updatedUser == null)
                    return ApiResponse<AccountResponseDto>.Fail(500, "Failed to retrieve updated account information");

                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == updatedUser.UserId.ToString()).FirstOrDefaultAsync();
                if (userConfig == null)
                    return ApiResponse<AccountResponseDto>.Fail(404, "User Config profile not found");

                var accountResponse = IdentityMappingProfile.MapToResponseDto(updatedAccount, updatedUser, userConfig);
                return ApiResponse<AccountResponseDto>.Success(accountResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AccountResponseDto>.Fail(500, "An error occurred while updating account information.");
            }
        }

        public async Task<ApiResponse<bool>> UpdateFaceAsync(UpdateFaceDto updateDto)
        {
            try
            {
                if (!updateDto.AccountId.HasValue)
                    return ApiResponse<bool>.Fail(400, "AccountId is required");

                var accountId = updateDto.AccountId.Value;
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                await _accountRepository.UpdateAsync(accountId, acc =>
                {
                    acc.FaceEmbedding = updateDto.FaceEmbedding;
                });

                var updatedAccount = await _accountRepository.GetByIdAsync(accountId);

                if (updatedAccount.FaceEmbedding == null)
                    return ApiResponse<bool>.Fail(500, "Failed to retrieve updated account information");

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while updating account information.");
            }
        }

        public async Task<ApiResponse<bool>> ChangePasswordAsync(Guid accountId, ChangePasswordDto changePasswordDto)
        {
            try
            {
                var passwordValidation = ValidationUtils.ValidatePassword(changePasswordDto.NewPassword);
                if (!passwordValidation.IsValid)
                    return ApiResponse<bool>.Fail(400, passwordValidation.ErrorMessage!);

                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                if (!BCrypt.Net.BCrypt.Verify(changePasswordDto.CurrentPassword, account.PasswordHash))
                    return ApiResponse<bool>.Fail(400, "Current password is incorrect");

                await _accountRepository.UpdateAsync(accountId, acc =>
                {
                    acc.PasswordHash = BCrypt.Net.BCrypt.HashPassword(changePasswordDto.NewPassword);
                });

                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == accountId);

                var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
                if (user != null)
                {
                    await _emailService.SendPasswordChangeNotificationAsync(account.Email, user.FullName, false);
                }

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while changing password.");
            }
        }

        public async Task<ApiResponse<bool>> DeactivateAccountAsync(Guid accountId)
        {
            try
            {
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                if (account.IsActive == true)
                {
                    var update = await _accountRepository.UpdateAsync(accountId, acc =>
                    {
                        acc.IsActive = false;
                        acc.IsOnline = false;
                    });
                    await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == accountId);
                    if (update == false)
                    {
                        return ApiResponse<bool>.Fail(500, "Failed to deactivate account");
                    }
                }
                else if (account.IsActive == false)
                {
                    var update = await _accountRepository.UpdateAsync(accountId, acc =>
                    {
                        acc.IsActive = true;
                        acc.IsOnline = false;
                    });
                    if (update == false)
                    {
                        return ApiResponse<bool>.Fail(500, "Failed to activate account");
                    }
                }
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while deactivating account.");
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

                await _accountRepository.UpdateAsync(accountId, acc =>
                {
                    acc.IsActive = true;
                });

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while activating account.");
            }
        }

        public async Task<ApiResponse<bool>> LogoutAsync(Guid accountId)
        {
            try
            {
                var account = await _accountRepository.GetByIdAsync(accountId);
                if (account == null)
                    return ApiResponse<bool>.Fail(404, "Account not found");

                await _accountRepository.UpdateAsync(accountId, acc =>
                {
                    acc.IsOnline = false;
                    acc.LastActiveAt = DateTime.UtcNow;
                });

                await _mongoDbContext.AuthSessions.DeleteManyAsync(s => s.AccountId == accountId);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred during logout.");
            }
        }

        public async Task<ApiResponse<AuthResponseDto>> RefreshTokenAsync(string refreshToken)
        {
            try
            {
                var session = await _jwtService.GetSessionByRefreshTokenAsync(refreshToken);
                if (session == null)
                    return ApiResponse<AuthResponseDto>.Fail(401, "Invalid refresh token");

                var account = await _accountRepository.GetByIdAsync(session.AccountId);
                if (account == null)
                    return ApiResponse<AuthResponseDto>.Fail(404, "Account not found");

                if (!account.IsActive)
                    return ApiResponse<AuthResponseDto>.Fail(403, "Account is not active");

                var newAccessToken = _jwtService.GenerateAccessToken(account);
                var newRefreshToken = _jwtService.GenerateRefreshToken();

                var sessionUpdate = Builders<AuthSession>.Update
                    .Set(s => s.RefreshToken, newRefreshToken)
                    .Set(s => s.LastUsedAt, DateTime.UtcNow);

                await _mongoDbContext.AuthSessions.UpdateOneAsync(s => s.SessionId == session.SessionId, sessionUpdate);

                await _accountRepository.UpdateAsync(account.AccountId, acc =>
                {
                    acc.LastActiveAt = DateTime.UtcNow;
                    acc.LastLogin = DateTime.UtcNow;
                    acc.IsOnline = true;
                });

                var user = await _mongoDbContext.Users.Find(u => u.AccountId == account.AccountId.ToString()).FirstOrDefaultAsync();
                if (user == null)
                    return ApiResponse<AuthResponseDto>.Fail(404, "User profile not found");

                var userConfig = await _mongoDbContext.UserConfigs.Find(c => c.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                if (userConfig == null)
                    return ApiResponse<AuthResponseDto>.Fail(404, "User Config profile not found");

                var authResponse = IdentityMappingProfile.MapToAuthResponseDto(newAccessToken, newRefreshToken, account, user, userConfig);
                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred while refreshing token.");
            }
        }

        public async Task<ApiResponse<AuthResponseDto>> CreateAdminAsync(RegisterAccountDto registerDto)
        {
            try
            {
                var validationErrors = ValidationUtils.ValidateRegistration(
                    registerDto.Username, 
                    registerDto.Email, 
                    registerDto.Password, 
                    registerDto.FullName, 
                    registerDto.Phone, 
                    registerDto.DateOfBirth);

                if (validationErrors.Any())
                    return ApiResponse<AuthResponseDto>.Fail(400, string.Join("; ", validationErrors));

                var existingUsername = await _accountRepository.GetByUsernameAsync(registerDto.Username);
                if (existingUsername != null)
                    return ApiResponse<AuthResponseDto>.Fail(400, "Username already exists");

                var existingEmail = await _accountRepository.GetByEmailAsync(registerDto.Email);
                if (existingEmail != null)
                    return ApiResponse<AuthResponseDto>.Fail(400, "Email already exists");

                registerDto.Role = Role.Admin;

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

                var accessToken = _jwtService.GenerateAccessToken(account);
                var refreshToken = _jwtService.GenerateRefreshToken();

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

                await _emailService.SendWelcomeEmailAsync(account.Email, user.FullName);

                var authResponse = IdentityMappingProfile.MapToAuthResponseDto(accessToken, refreshToken, account, user, userConfig);
                return ApiResponse<AuthResponseDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AuthResponseDto>.Fail(500, "An error occurred while creating admin account.");
            }
        }

        public async Task<ApiResponse<AccountResponseForCollaboratorDto>> CreateCollaboratorAsync(RegisterAccountForCollaboratorDto registerDto)
        {
            try
            {
                var usernameValidation = ValidationUtils.ValidateUsername(registerDto.Username);
                if (!usernameValidation.IsValid)
                    return ApiResponse<AccountResponseForCollaboratorDto>.Fail(400, usernameValidation.ErrorMessage!);

                var emailValidation = ValidationUtils.ValidateEmail(registerDto.Email);
                if (!emailValidation.IsValid)
                    return ApiResponse<AccountResponseForCollaboratorDto>.Fail(400, emailValidation.ErrorMessage!);

                var passwordValidation = ValidationUtils.ValidatePassword(registerDto.Password);
                if (!passwordValidation.IsValid)
                    return ApiResponse<AccountResponseForCollaboratorDto>.Fail(400, passwordValidation.ErrorMessage!);

                if (!string.IsNullOrEmpty(registerDto.FullName))
                {
                    var fullNameValidation = ValidationUtils.ValidateFullName(registerDto.FullName);
                    if (!fullNameValidation.IsValid)
                        return ApiResponse<AccountResponseForCollaboratorDto>.Fail(400, fullNameValidation.ErrorMessage!);
                }

                var phoneValidation = ValidationUtils.ValidatePhone(registerDto.Phone);
                if (!phoneValidation.IsValid)
                    return ApiResponse<AccountResponseForCollaboratorDto>.Fail(400, phoneValidation.ErrorMessage!);

                var dobValidation = ValidationUtils.ValidateDateOfBirth(registerDto.DateOfBirth);
                if (!dobValidation.IsValid)
                    return ApiResponse<AccountResponseForCollaboratorDto>.Fail(400, dobValidation.ErrorMessage!);

                var existingUsername = await _accountRepository.GetByUsernameAsync(registerDto.Username);
                if (existingUsername != null)
                    return ApiResponse<AccountResponseForCollaboratorDto>.Fail(400, "Username already exists");

                // Check for verified account with this email (case-insensitive)
                var verifiedAccount = await _accountRepository.GetVerifiedAccountByEmailIgnoreCaseAsync(registerDto.Email);
                if (verifiedAccount != null)
                    return ApiResponse<AccountResponseForCollaboratorDto>.Fail(400, "Email is already registered and verified");

                // Check for exact email match (for any account)
                var existingEmail = await _accountRepository.GetByEmailAsync(registerDto.Email);
                if (existingEmail != null)
                    return ApiResponse<AccountResponseForCollaboratorDto>.Fail(400, "Email already exists");

                var account = new Account
                {
                    AccountId = Guid.NewGuid(),
                    Username = registerDto.Username,
                    Email = registerDto.Email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                    Role = Role.Collaborator,
                    IsActive = true,
                    IsEmailVerified = true,
                    FaceEmbedding = null,
                    IsOnline = false,
                    LastActiveAt = DateTime.UtcNow,
                    LastLoginDevice = "Unknown",
                    LastLoginIP = "Unknown",
                    LastLoginLocation = "Unknown",
                    CurrentTokenId = null,
                    CreatedAt = DateTime.UtcNow,
                    LastLogin = DateTime.UtcNow
                };

                await _accountRepository.CreateAsync(account);

                var user = new User
                {
                    UserId = Guid.NewGuid(),
                    AccountId = account.AccountId.ToString(),
                    FullName = registerDto.FullName ?? "Vezzy Collaborator Account",
                    Email = registerDto.Email,
                    Phone = registerDto.Phone,
                    Gender = Gender.Unknow,
                    Dob = registerDto.DateOfBirth,
                    AvatarUrl = GetDefaultAvatar(Gender.Unknow),
                    CreatedAt = DateTime.UtcNow
                };

                await _mongoDbContext.Users.InsertOneAsync(user);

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

                var eventCollab = new EventCollaborator
                {
                    ECId = Guid.NewGuid(),
                    AccountId = account.AccountId.ToString(),
                    AddedAt = DateTime.UtcNow,
                    AddedBy = registerDto.EMId.ToString(),
                    EventId = new List<string>()
                };

                await _mongoDbContext.EventCollaborators.InsertOneAsync(eventCollab);

                var noti = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = user.UserId.ToString(),
                    NotificationTitle = "Welcome to Vezzy",
                    NotificationMessage = "Your account has been successfully created.",
                    NotificationType = NotificationType.Welcome,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow

                };
                await _mongoDbContext.Notifications.InsertOneAsync(noti);

                var accessToken = _jwtService.GenerateAccessToken(account);
                var refreshToken = _jwtService.GenerateRefreshToken();

                var authSession = new AuthSession
                {
                    SessionId = Guid.NewGuid(),
                    AccountId = account.AccountId,
                    RefreshToken = refreshToken,
                    DeviceInfo = "Unknown",
                    IpAddress = "Unknown",
                    Location = "Unknown",
                    IsActive = true,
                    ExpiresAt = DateTime.UtcNow.AddDays(7),
                    CreatedAt = DateTime.UtcNow,
                    LastUsedAt = DateTime.UtcNow
                };

                await _mongoDbContext.AuthSessions.InsertOneAsync(authSession);

                var password = registerDto.Password;

                await _emailService.SendWelcomeEmailToCollaboratorAsync(account.Email, user.FullName);

                var authResponse = IdentityMappingProfile.MapToResponseCollabDto(account, user, password);
                return ApiResponse<AccountResponseForCollaboratorDto>.Success(authResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<AccountResponseForCollaboratorDto>.Fail(500, "An error occurred while creating admin account.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllAccountsAsync(int page, int pageSize)
        {
            try
            {
                var result = await _accountRepository.GetAllAccountsAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving accounts.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllAdminsAsync(int page, int pageSize)
        {
            try
            {
                var result = await _accountRepository.GetAllAdminsAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving admin accounts.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllUsersAsync(int page, int pageSize)
        {
            try
            {
                var result = await _accountRepository.GetAllUsersAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving user accounts.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllEventManagersAsync(int page, int pageSize)
        {
            try
            {
                var result = await _accountRepository.GetAllEventManagersAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving event manager accounts.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllCollaboratorsAsync(int page, int pageSize)
        {
            try
            {
                var result = await _accountRepository.GetAllCollaboratorsAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving collaborator accounts.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllBlockedUsersAsync(int page, int pageSize)
        {
            try
            {
                var result = await _accountRepository.GetAllBlockedUsersAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving blocked accounts.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllInactiveAccountsAsync(int page, int pageSize)
        {
            try
            {
                var result = await _accountRepository.GetAllInactiveAccountsAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving inactive accounts.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllOnlineAccountsAsync(int page, int pageSize)
        {
            try
            {
                var result = await _accountRepository.GetAllOnlineAccountsAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving online accounts.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseDto>>> GetAllOfflineAccountsAsync(int page, int pageSize)
        {
            try
            {
                var result = await _accountRepository.GetAllOfflineAccountsAsync(page, pageSize);
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseDto>>.Fail(500, "An error occurred while retrieving offline accounts.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AccountResponseForCollaboratorDto>>> GetAllCollaboratorsByEventManagerAsync(int page, int pageSize, Guid accountId)
        {
            try
            {
                var result = await _accountRepository.GetAllCollaboratorsByEventManagerAsync(page, pageSize, accountId);
                return ApiResponse<PaginatedResponseDto<AccountResponseForCollaboratorDto>>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<AccountResponseForCollaboratorDto>>.Fail(500, "An error occurred while retrieving collaborators.");
            }
        }
    }
} 