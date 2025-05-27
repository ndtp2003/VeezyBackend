using System.ComponentModel.DataAnnotations;
using SharedPref.Enums;
using Data.Mongo.Entities;

namespace IdentityService.Application.DTOs
{
    public class RegisterAccountDto
    {
        [Required]
        public string Username { get; set; } = null!;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = null!;

        [Required]
        public Role Role { get; set; }

        [Required]
        public Gender Gender { get; set; }

        [Required]
        public string FullName { get; set; } = null!;

        [Required]
        public DateOnly DateOfBirth { get; set; }

        public string? DeviceInfo { get; set; }
        public string? IpAddress { get; set; }
        public string? Location { get; set; }
    }

    public class UpdateProfileDto
    {
        public string? Username { get; set; }
        [EmailAddress]
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Password { get; set; }
        public Role? Role { get; set; }
        public Gender? Gender { get; set; }
        public string? FullName { get; set; }
        public DateOnly? DateOfBirth { get; set; }
        public string? DeviceInfo { get; set; }
        public string? IpAddress { get; set; }
        public string? Location { get; set; }
    }

    public class LoginAccountDto
    {
        [Required]
        public string Username { get; set; } = null!;

        [Required]
        public string Password { get; set; } = null!;

        public string? DeviceInfo { get; set; }
        public string? IpAddress { get; set; }
        public string? Location { get; set; }
    }

    public class AccountResponseDto
    {
        public Guid AccountId { get; set; }
        public Guid UserId { get; set; }
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public Role Role { get; set; }
        public Gender Gender { get; set; }
        public string? Avatar { get; set; }
        public bool IsActive { get; set; }
        public bool IsEmailVerified { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastLogin { get; set; }
        public bool IsOnline { get; set; }
        public DateTime? LastActiveAt { get; set; }
        public string? LastLoginDevice { get; set; }
        public string? LastLoginIP { get; set; }
        public string? LastLoginLocation { get; set; }
        public UserConfigDto? UserConfig { get; set; }
        public AuthSessionDto? CurrentSession { get; set; }
        public List<Category> Categories { get; set; } = new List<Category>();
    }

    public class AuthResponseDto
    {
        public string AccessToken { get; set; } = null!;
        public string RefreshToken { get; set; } = null!;
        public AccountResponseDto Account { get; set; } = null!;
    }

    public class ChangePasswordDto
    {
        [Required]
        public string CurrentPassword { get; set; } = null!;

        [Required]
        public string NewPassword { get; set; } = null!;
    }

    public class RefreshTokenDto
    {
        [Required]
        public string RefreshToken { get; set; }
    }

    public class UserConfigDto
    {
        public Language Language { get; set; }
        public Theme Theme { get; set; }
        public bool ReceiveEmail { get; set; }
        public bool ReceiveNotify { get; set; }
    }

    public class AuthSessionDto
    {
        public string DeviceInfo { get; set; } = null!;
        public string IpAddress { get; set; } = null!;
        public string Location { get; set; } = null!;
        public DateTime LastUsedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
    }

    public class UserCategoryDto
    {
        public Guid CategoryId { get; set; }
        public string CategoryName { get; set; } = null!;
    }

    public class VerifyEmailDto
    {
        [Required]
        public string Email { get; set; } = null!;

        [Required]
        public string VerificationCode { get; set; } = null!;
    }

    public class ForgotPasswordDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
    }

    public class ResetPasswordDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;

        [Required]
        public string VerificationCode { get; set; } = null!;

        [Required]
        [MinLength(6)]
        public string NewPassword { get; set; } = null!;
    }

    public class ResendVerificationDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
    }
} 