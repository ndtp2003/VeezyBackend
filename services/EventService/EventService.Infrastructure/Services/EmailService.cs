using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using SharedPref.Enums;

namespace EventService.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly MongoDbContext _mongoContext;

    public EmailService(IOptions<EmailSettings> emailSettings, MongoDbContext mongoContext)
    {
        _emailSettings = emailSettings.Value;
        _mongoContext = mongoContext;
    }

    private async Task SendEmailAsync(string email, string subject, string body)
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

    private async Task<Language> GetUserLanguageAsync(string email)
    {
        try
        {
            // First find the user by email
            var user = await _mongoContext.Users
                .Find(u => u.Email == email)
                .FirstOrDefaultAsync();
            
            if (user == null)
                return Language.Default;

            // Then find the user config by userId
            var userConfig = await _mongoContext.UserConfigs
                .Find(uc => uc.UserId == user.UserId.ToString())
                .FirstOrDefaultAsync();
            
            return userConfig?.Language ?? Language.Default;
        }
        catch
        {
            return Language.Default;
        }
    }

    private bool IsVietnamese(Language language)
    {
        return language == Language.Vie;
    }

    private string GetEmailTemplate(string content, string headerText = "")
    {
        return @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <meta name=""x-apple-disable-message-reformatting"">
    <meta http-equiv=""x-ua-compatible"" content=""ie=edge"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1"">
    <meta name=""format-detection"" content=""telephone=no, date=no, address=no, email=no"">
    <title>Veezy Event Notification</title>
    <style>
        @media screen {
            .hover-bg-blue-600:hover {
                background-color: #2563eb !important;
            }
            .hover-text-decoration-underline:hover {
                text-decoration: underline !important;
            }
        }
        @media (max-width: 600px) {
            .sm-w-full {
                width: 100% !important;
            }
            .sm-py-8 {
                padding-top: 32px !important;
                padding-bottom: 32px !important;
            }
            .sm-px-6 {
                padding-left: 24px !important;
                padding-right: 24px !important;
            }
            .sm-leading-8 {
                line-height: 32px !important;
            }
        }
    </style>
</head>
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

    public async Task<bool> SendEventNotificationAsync(string eventId, string subject, string content, string senderAccountId, List<string> recipientEmails)
    {
        try
        {
            var batchId = Guid.NewGuid().ToString();
            var sentCount = 0;
            var failedCount = 0;

            foreach (var email in recipientEmails)
            {
                try
                {
                    // Get user's language preference
                    var language = await GetUserLanguageAsync(email);
                    var isVietnamese = IsVietnamese(language);

                    string emailContent, headerText;

                    if (isVietnamese)
                    {
                        // Vietnamese
                        headerText = "Thông báo sự kiện";
                        emailContent = $@"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Thông báo sự kiện 📢
    </h1>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f3f4f6; border-radius: 4px;"">
    {content}
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        Thông báo này được gửi bởi ban tổ chức sự kiện.
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Trân trọng,<br>Đội ngũ Veezy
    </p>
</div>";
                    }
                    else
                    {
                        // English (Default and Eng)
                        headerText = "Event Notification";
                        emailContent = $@"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Event Notification 📢
    </h1>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f3f4f6; border-radius: 4px;"">
    {content}
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        This notification was sent by the event organizer.
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Best regards,<br>The Veezy Team
    </p>
</div>";
                    }

                    // Send email
                    await SendEmailAsync(email, subject, GetEmailTemplate(emailContent, headerText));

                    // Log successful email
                    var emailLog = new EmailLog
                    {
                        EmailLogId = Guid.NewGuid(),
                        ToEmail = email,
                        Subject = subject,
                        Type = "EventNotification",
                        RelatedId = eventId,
                        EmailStatus = true,
                        Content = content,
                        SenderAccountId = senderAccountId,
                        EventId = eventId,
                        BatchId = batchId,
                        SentAt = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };

                    await _mongoContext.EmailLogs.InsertOneAsync(emailLog);
                    sentCount++;
                }
                catch (Exception ex)
                {
                    // Log failed email
                    var emailLog = new EmailLog
                    {
                        EmailLogId = Guid.NewGuid(),
                        ToEmail = email,
                        Subject = subject,
                        Type = "EventNotification",
                        RelatedId = eventId,
                        EmailStatus = false,
                        Content = content,
                        SenderAccountId = senderAccountId,
                        EventId = eventId,
                        BatchId = batchId,
                        SentAt = null,
                        CreatedAt = DateTime.UtcNow
                    };

                    await _mongoContext.EmailLogs.InsertOneAsync(emailLog);
                    failedCount++;
                    Console.WriteLine($"Failed to send email to {email}: {ex.Message}");
                }
            }

            Console.WriteLine($"Email batch {batchId}: {sentCount} sent, {failedCount} failed");
            return sentCount > 0; // Return true if at least one email was sent
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to send event notifications: {ex.Message}");
            return false;
        }
    }

    public async Task<List<EmailLogDto>> GetEmailHistoryByEventAsync(string eventId, int page, int pageSize)
    {
        try
        {
            var emailLogs = await _mongoContext.EmailLogs
                .Find(log => log.EventId == eventId && log.Type == "EventNotification")
                .SortByDescending(log => log.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Limit(pageSize)
                .ToListAsync();

            // Group by BatchId to get unique notifications
            var grouped = emailLogs
                .Where(log => !string.IsNullOrEmpty(log.BatchId))
                .GroupBy(log => log.BatchId)
                .Select(group => new EmailLogDto
                {
                    BatchId = group.Key,
                    Subject = group.First().Subject ?? "",
                    Content = group.First().Content ?? "",
                    SenderAccountId = group.First().SenderAccountId ?? "",
                    RecipientCount = group.Count(),
                    SentAt = group.First().CreatedAt
                })
                .ToList();

            return grouped;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to get email history: {ex.Message}");
            return new List<EmailLogDto>();
        }
    }
}

public class EmailSettings
{
    public string SmtpHost { get; set; } = null!;
    public int SmtpPort { get; set; }
    public string SmtpUsername { get; set; } = null!;
    public string SmtpPassword { get; set; } = null!;
    public string FromEmail { get; set; } = null!;
    public string FromName { get; set; } = null!;
} 