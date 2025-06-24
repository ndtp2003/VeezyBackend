using SharedPref.Enums;
using Data.Mongo.Entities;
using IdentityService.Application.Common;

namespace IdentityService.Application.DTOs.Responses
{
    public class AccountResponseDto
    {
        public Guid AccountId { get; set; }
        public Guid UserId { get; set; }
        public string Username { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Phone { get; set; }
        public Role Role { get; set; }
        public Gender Gender { get; set; }
        public DateTime? Dob { get; set; }
        public string? Location { get; set; }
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
        //public AuthSessionDto? CurrentSession { get; set; }
    }
} 