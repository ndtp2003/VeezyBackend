using System;
using SharedPref.Enums;

namespace EventService.Application.DTOs.Responses
{
    public class UserResponseDto
    {
        public Guid ECId { get; set; }
        public Guid UserId { get; set; }
        public string AccountId { get; set; } = null!;
        public string FullName { get; set; } = null!;
        public string? Phone { get; set; }
        public string Email { get; set; } = null!;
        public string? AvatarUrl { get; set; }
        public Gender Gender { get; set; }
        public DateTime? Dob { get; set; }
        public string? Location { get; set; }
        public DateTime CreatedAt { get; set; }
    }
} 