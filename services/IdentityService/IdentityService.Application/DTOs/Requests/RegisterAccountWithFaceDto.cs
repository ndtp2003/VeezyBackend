using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs.Requests
{
    public class RegisterAccountWithFaceDto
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
        public DateTime DateOfBirth { get; set; }

        [Required]
        public float[]? FaceEmbedding { get; set; } = null!;

        [Required]
        public IFormFile? FaceImage { get; set; }

        public string? DeviceInfo { get; set; }
        public string? IpAddress { get; set; }
        public string? Location { get; set; }
    }
} 