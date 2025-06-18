using System.ComponentModel.DataAnnotations;
using Data.Mongo.Entities;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs.Requests
{
    public class UpdateUserDto
    {
        [Required]
        public string FullName { get; set; } = null!;
        
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
        
        [Phone]
        public string? Phone { get; set; }
        
        public string? Location { get; set; }
        
        public DateTime? Dob { get; set; }
        
        public Gender Gender { get; set; }
        
        public Role Role { get; set; }
        
        public string? AvatarUrl { get; set; }
        
        //public List<Category> Categories { get; set; } = new List<Category>();
    }
} 