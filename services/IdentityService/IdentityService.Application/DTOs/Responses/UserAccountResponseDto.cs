using System;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs.Responses
{
    public class UserAccountResponseDto
    {
        // User fields
        public Guid UserId { get; set; }
        public string FullName { get; set; } = null!;
        public string? Phone { get; set; }
        public string Email { get; set; } = null!;
        public string? AvatarUrl { get; set; }
        public Gender Gender { get; set; }
        public DateTime? Dob { get; set; }
        public string? Location { get; set; }
        public DateTime CreatedAt { get; set; }

        // Account fields
        public Guid AccountId { get; set; }
        public string Username { get; set; } = null!;
        public Role Role { get; set; }
        public bool IsActive { get; set; }
        public bool IsEmailVerified { get; set; }
        public bool IsOnline { get; set; }
        public DateTime LastActiveAt { get; set; }
        public DateTime LastLogin { get; set; }
    }
} 