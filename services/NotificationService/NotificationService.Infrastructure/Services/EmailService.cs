using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;
using Data.Mongo;

namespace NotificationService.Infrastructure.Services
{
    public class EmailService : INotificationEmailService
    {
        private readonly NotificationEmailSettings _emailSettings;
        private readonly MongoDbContext _mongoDbContext;

        public EmailService(IOptions<NotificationEmailSettings> emailSettings, MongoDbContext mongoDbContext)
        {
            _emailSettings = emailSettings.Value;
            _mongoDbContext = mongoDbContext;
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

        public async Task SendBatchNotificationEmailAsync(
            string subject,
            string body,
            string? senderAccountId,
            string? batchId,
            string? type = null,
            string? relatedId = null,
            string? eventId = null,
            int totalRecipients = 0,
            bool emailStatus = true,
            string? error = null)
        {
            try
            {
                // Gửi email cho từng user đã được thực hiện ở ngoài, method này chỉ ghi log 1 lần cho batch
                var emailLog = new Data.Mongo.Entities.EmailLog
                {
                    EmailLogId = Guid.NewGuid(),
                    ToEmail = $"Batch of {totalRecipients} users",
                    Subject = subject,
                    Type = type ?? "BatchNotification",
                    RelatedId = relatedId,
                    Content = body,
                    SenderAccountId = senderAccountId,
                    EventId = eventId,
                    BatchId = batchId,
                    EmailStatus = emailStatus,
                    SentAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                // Lưu log vào EmailLogs
                await _mongoDbContext.EmailLogs.InsertOneAsync(emailLog);
            }
            catch (Exception ex)
            {
                // Nếu ghi log lỗi thì cũng không throw ra ngoài để tránh ảnh hưởng batch
            }
        }

        private string GetEmailTemplate(string content, string headerText = "")
        {
            return @"<!DOCTYPE html>
<html>
<head><meta charset=""UTF-8""></head>
<body style=""margin: 0; width: 100%; padding: 0; word-break: break-word; -webkit-font-smoothing: antialiased; background-color: #f3f4f6;"">
    <div style=""display: none;"">" + headerText + @"</div>
    <div role=""article"" aria-roledescription=""email"" aria-label=""" + headerText + @""" lang=""en"">
        <table style=""width: 100%; font-family: ui-sans-serif, system-ui, -apple-system, 'Segoe UI', sans-serif;"" cellpadding=""0"" cellspacing=""0"" role=""presentation"">
            <tr>
                <td align=""center"" style=""background-color: #f3f4f6;"">
                    <table class=""sm-w-full"" style=""width: 600px;"" cellpadding=""0"" cellspacing=""0"" role=""presentation"">
                        <tr>
                            <td class=""sm-py-8 sm-px-6"" style=""padding: 32px 48px; text-align: center;"">
                                <a>
                                    <img src=""https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars/f2247cf7-105b-439d-a2a1-d7490fca53b1.jpg"" width=""100"" alt=""Veezy"" style=""border: 0; max-width: 100%; vertical-align: middle; height: auto;"">
                                </a>
                            </td>
                        </tr>
                        <tr>
                            <td align=""center"" class=""sm-px-6"">
                                <table style=""width: 100%;"" cellpadding=""0"" cellspacing=""0"" role=""presentation"">
                                    <tr>
                                        <td class=""sm-px-6"" style=""border-radius: 4px; background-color: #ffffff; padding: 48px; text-align: left; font-size: 16px; line-height: 24px; color: #1f2937; box-shadow: 0 1px 2px 0 rgba(0, 0, 0, 0.05);"">
" + content + @"
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style=""height: 48px;""></td>
                                    </tr>
                                    <tr>
                                        <td style=""padding-left: 24px; padding-right: 24px; text-align: center; font-size: 12px; color: #4b5563;"">
                                            <p style=""margin: 0; margin-bottom: 16px; text-transform: uppercase;"">
                                                Powered by Veezy
                                            </p>
                                            <p style=""margin: 0; font-style: italic;"">
                                                This is an automated message, please do not reply.
                                            </p>
                                            <p style=""cursor: default;"">
                                                <a href=""https://veezy.com/terms"" class=""hover-text-decoration-underline"" style=""color: #3b82f6; text-decoration: none;"">Terms</a>
                                                &bull;
                                                <a href=""https://veezy.com/privacy"" class=""hover-text-decoration-underline"" style=""color: #3b82f6; text-decoration: none;"">Privacy</a>
                                            </p>
                                        </td>
                                    </tr>
                                </table>
                            </td>
                        </tr>
                    </table>
                </td>
            </tr>
        </table>
    </div>
</body>
</html>";
        }

        // Hàm render nội dung email notification theo ngôn ngữ
        public (string subject, string body) RenderNotificationEmailContent(string fullName, string title, string message, string? redirectUrl, string language)
        {
            if (string.IsNullOrEmpty(language) || language == "Default" || language == "Eng" || language == "0" || language == "2")
            {
                // English
                var subject = $"[Veezy] {title}";
                var content = $@"<div style='text-align: left;'>
    <h2 style='color: #1E40AF; margin-bottom: 16px;'>Hello {fullName ?? ""},</h2>
    <p style='margin-bottom: 16px;'>You have received a new notification from Veezy:</p>
    <p style='margin-bottom: 8px;'><b>Title:</b> {title}</p>
    <p style='margin-bottom: 16px;'><b>Content:</b> {message}</p>
    {(string.IsNullOrEmpty(redirectUrl) ? "" : $"<a href='{redirectUrl}' style='display:inline-block;margin-top:24px;padding:12px 24px;background:#3b82f6;color:#fff;text-decoration:none;border-radius:4px;'>View Details</a>")}
    <p style='margin-top: 32px; color: #6b7280;'>Best regards,<br>The Veezy Team</p>
</div>";
                return (subject, GetEmailTemplate(content, title));
            }
            else // Vie
            {
                var subject = $"[Veezy] {title}";
                var content = $@"<div style='text-align: left;'>
    <h2 style='color: #1E40AF; margin-bottom: 16px;'>Xin chào {fullName ?? ""},</h2>
    <p style='margin-bottom: 16px;'>Bạn vừa nhận được một thông báo mới từ hệ thống Veezy:</p>
    <p style='margin-bottom: 8px;'><b>Tiêu đề:</b> {title}</p>
    <p style='margin-bottom: 16px;'><b>Nội dung:</b> {message}</p>
    {(string.IsNullOrEmpty(redirectUrl) ? "" : $"<a href='{redirectUrl}' style='display:inline-block;margin-top:24px;padding:12px 24px;background:#3b82f6;color:#fff;text-decoration:none;border-radius:4px;'>Xem chi tiết</a>")}
    <p style='margin-top: 32px; color: #6b7280;'>Trân trọng,<br>Đội ngũ Veezy</p>
</div>";
                return (subject, GetEmailTemplate(content, title));
            }
        }
    }
} 