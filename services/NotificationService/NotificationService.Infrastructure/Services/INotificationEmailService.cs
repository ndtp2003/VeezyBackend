namespace NotificationService.Infrastructure.Services
{
    public interface INotificationEmailService
    {
        Task SendNotificationEmailAsync(string email, string subject, string body);
    }
} 