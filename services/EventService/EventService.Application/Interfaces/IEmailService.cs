namespace EventService.Application.Interfaces;

public interface IEmailService
{
    Task<bool> SendEventNotificationAsync(string eventId, string subject, string content, string senderAccountId, List<string> recipientEmails);
    Task<List<EmailLogDto>> GetEmailHistoryByEventAsync(string eventId, int page, int pageSize);
}

public class EmailLogDto
{
    public string BatchId { get; set; } = null!;
    public string Subject { get; set; } = null!;
    public string Content { get; set; } = null!;
    public string SenderAccountId { get; set; } = null!;
    public int RecipientCount { get; set; }
    public DateTime SentAt { get; set; }
} 