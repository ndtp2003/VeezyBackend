namespace IdentityService.Application.Interfaces
{
    public interface IEmailService
    {
        Task SendVerificationEmailAsync(string email, string verificationCode);
        Task SendPasswordResetEmailAsync(string email, string verificationCode);
        Task SendWelcomeEmailAsync(string email, string fullName);
        Task SendWelcomeEmailToCollaboratorAsync(string email, string fullName);
        Task SendPasswordChangeNotificationAsync(string email, string fullName, bool isReset);
    }
} 