using System.ComponentModel.DataAnnotations;
using SharedPref.Enums;

namespace IdentityService.Application.DTOs.Requests
{
    public class RegisterAccountForCollaboratorDto
    {
        [Required]
        public string Username { get; set; } = null!;

        [Required]
        public Guid EMId { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
        
        public string? Phone { get; set; }

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = null!;

        [Required]
        public string? FullName { get; set; } = null!;
        public DateTime? DateOfBirth { get; set; }
    }
} 