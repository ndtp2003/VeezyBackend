namespace IdentityService.Application.Interfaces
{
    public interface IEmailService
    {
        Task SendVerificationEmailAsync(string email, string verificationCode);
        Task SendPasswordResetEmailAsync(string email, string verificationCode);
    }
} 