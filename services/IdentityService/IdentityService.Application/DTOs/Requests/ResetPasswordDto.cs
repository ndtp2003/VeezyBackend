using System.ComponentModel.DataAnnotations;

namespace IdentityService.Application.DTOs.Requests
{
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
} 