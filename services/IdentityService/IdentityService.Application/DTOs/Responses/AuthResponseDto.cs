namespace IdentityService.Application.DTOs.Responses
{
    public class AuthResponseDto
    {
        public string AccessToken { get; set; } = null!;
        public string RefreshToken { get; set; } = null!;
        public AccountResponseDto Account { get; set; } = null!;
    }
} 