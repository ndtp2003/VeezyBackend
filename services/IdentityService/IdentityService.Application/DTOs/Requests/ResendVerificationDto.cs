using System.ComponentModel.DataAnnotations;

namespace IdentityService.Application.DTOs.Requests
{
    public class ResendVerificationDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
    }
} 