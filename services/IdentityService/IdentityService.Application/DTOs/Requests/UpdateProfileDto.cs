using System.ComponentModel.DataAnnotations;
using Data.Mongo.Entities;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs.Requests
{
    public class UpdateProfileDto
    {
        [Required]
        public string FullName { get; set; } = null!;
        
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
        
        [Phone]
        public string? Phone { get; set; }
        
        public DateTime? Dob { get; set; }
        
        public Gender Gender { get; set; }
        
        public string? Location { get; set; }
        
        public string? AvatarUrl { get; set; }
    }
} 