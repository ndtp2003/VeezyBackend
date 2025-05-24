using System.ComponentModel.DataAnnotations;
using Data.Mongo.Entities;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs
{
    public class UpdateUserDto
    {
        [Required]
        public string FullName { get; set; }
        
        [Required]
        [EmailAddress]
        public string Email { get; set; }
        
        [Phone]
        public string? Phone { get; set; }
        
        public string? Location { get; set; }
        
        public DateOnly? Dob { get; set; }
        
        public Gender Gender { get; set; }
        
        public string? AvatarUrl { get; set; }
        
        public List<Category> Categories { get; set; } = new List<Category>();
    }
} 