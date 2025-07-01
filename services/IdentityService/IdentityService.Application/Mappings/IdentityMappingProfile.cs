using Data.Mongo.Entities;
using IdentityService.Application.DTOs.Responses;
using IdentityService.Application.Common;

namespace IdentityService.Application.Mappings
{
    public static class IdentityMappingProfile
    {
        public static AccountResponseDto MapToResponseDto(Account account, User user, UserConfig userConfig)
        {
            return new AccountResponseDto
            {
                AccountId = account.AccountId,
                UserId = user.UserId,
                Username = account.Username,
                FullName = user.FullName,
                Email = account.Email,
                Phone = user.Phone,
                Role = account.Role,
                Gender = user.Gender,
                Dob = user.Dob,
                Location = user.Location,
                Avatar = user.AvatarUrl,
                IsActive = account.IsActive,
                IsEmailVerified = account.IsEmailVerified,
                CreatedAt = account.GetCreatedAtInVietnamTime(),
                LastLogin = account.GetLastLoginInVietnamTime(),
                IsOnline = account.IsOnline,
                LastActiveAt = account.GetLastActiveAtInVietnamTime(),
                LastLoginDevice = account.LastLoginDevice,
                LastLoginIP = account.LastLoginIP,
                LastLoginLocation = account.LastLoginLocation,
                UserConfig = MapToUserConfigDto(userConfig) // Will be populated separately if needed
                //CurrentSession = null, // Will be populated separately if needed
            };
        }

        public static AccountResponseForCollaboratorDto MapToResponseCollabDto(Account account, User user, string password)
        {
            return new AccountResponseForCollaboratorDto {
                AccountId = account.AccountId,
                UserId = user.UserId,
                Username = account.Username,
                FullName = user.FullName,
                Email = account.Email,
                //Password = password,
            };
        }

        public static AuthResponseDto MapToAuthResponseDto(string accessToken, string refreshToken, Account account, User user, UserConfig userConfig)
        {
            return new AuthResponseDto
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                Account = MapToResponseDto(account, user, userConfig)
            };
        }



        public static UserConfigDto MapToUserConfigDto(UserConfig config)
        {
            return new UserConfigDto
            {
                Language = config.Language,
                Theme = config.Theme,
                ReceiveEmail = config.ReceiveEmail,
                ReceiveNotify = config.ReceiveNotify,
            };
        }

    }
} 