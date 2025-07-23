using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace NotificationService.Infrastructure.Services
{
    public class EmailService : INotificationEmailService
    {
        private readonly NotificationEmailSettings _emailSettings;

        public EmailService(IOptions<NotificationEmailSettings> emailSettings)
        {
            _emailSettings = emailSettings.Value;
        }

        public async Task SendNotificationEmailAsync(string email, string subject, string body)
        {
            try
            {
                using var client = new SmtpClient(_emailSettings.SmtpHost, _emailSettings.SmtpPort)
                {
                    EnableSsl = true,
                    Credentials = new NetworkCredential(_emailSettings.SmtpUsername, _emailSettings.SmtpPassword)
                };

                var message = new MailMessage
                {
                    From = new MailAddress(_emailSettings.FromEmail, _emailSettings.FromName),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };
                message.To.Add(email);

                await client.SendMailAsync(message);
            }
            catch (SmtpException ex)
            {
                throw new Exception($"Failed to send email: SMTP error - {ex.StatusCode}: {ex.Message}");
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to send email: {ex.Message}");
            }
        }
    }
} 