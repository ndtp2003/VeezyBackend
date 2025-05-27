using System.ComponentModel.DataAnnotations;

namespace IdentityService.Application.DTOs.Requests
{
    public class LoginAccountDto
    {
        [Required]
        public string Username { get; set; } = null!;

        [Required]
        public string Password { get; set; } = null!;

        public string? DeviceInfo { get; set; }
        public string? IpAddress { get; set; }
        public string? Location { get; set; }
    }
} 