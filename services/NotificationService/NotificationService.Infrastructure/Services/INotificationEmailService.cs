namespace NotificationService.Infrastructure.Services
{
    public interface INotificationEmailService
    {
        Task SendNotificationEmailAsync(string email, string subject, string body);
        Task SendBatchNotificationEmailAsync(
            string subject,
            string body,
            string? senderAccountId,
            string? batchId,
            string? type = null,
            string? relatedId = null,
            string? eventId = null,
            int totalRecipients = 0,
            bool emailStatus = true,
            string? error = null);
    }
} 