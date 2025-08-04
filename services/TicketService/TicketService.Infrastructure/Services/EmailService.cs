using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using TicketService.Application.DTOs.Responses;
using TicketService.Application.Interfaces;
using Data.Mongo;
using SharedPref.Enums;
using MongoDB.Driver;

namespace TicketService.Infrastructure.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly ITicketService _ticketService;
    private readonly MongoDbContext _mongoDbContext;

    public EmailService(IOptions<EmailSettings> emailSettings, ITicketService ticketService, MongoDbContext mongoDbContext)
    {
        _emailSettings = emailSettings.Value;
        _ticketService = ticketService;
        _mongoDbContext = mongoDbContext;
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
            var user = await _mongoDbContext.Users
                .Find(u => u.Email == email)
                .FirstOrDefaultAsync();
            
            if (user == null)
                return Language.Default;

            // Then find the user config by userId
            var userConfig = await _mongoDbContext.UserConfigs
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
    <title>Veezy Tickets</title>
    <style>
        @media screen {
            .hover-bg-green-600:hover {
                background-color: #059669 !important;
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

    public async Task SendTicketEmailAsync(string customerEmail, string customerName, OrderResponse order, List<TicketIssuedResponse> tickets)
    {
        var language = await GetUserLanguageAsync(customerEmail);
        var isVietnamese = IsVietnamese(language);

        var ticketHtmlTasks = tickets.Select(async ticket =>
        {
            var eventName = await _ticketService.GetEventNameAsync(ticket.EventId);
            var ticketName = await _ticketService.GetTicketNameAsync(ticket.TicketId);

            if (isVietnamese)
            {
                return $@"
            <div style=""margin: 24px 0; padding: 16px; background-color: #f8f9fa; border-radius: 4px; border-left: 4px solid #1E40AF;"">
                <img src=""{ticket.QrCodeUrl}"" alt=""Mã QR vé"" style=""width: 200px; height: 200px; display: block; margin: 0 auto 16px auto;"">
                <p style=""margin: 0; margin-bottom: 8px; font-size: 14px; color: #4b5563;"">
                    <strong>Tên sự kiện:</strong> {eventName}
                </p>
                <p style=""margin: 0; margin-bottom: 8px; font-size: 14px; color: #4b5563;"">
                    <strong>Loại vé:</strong> {ticketName}
                </p>
            </div>";
            }
            else
            {
                return $@"
            <div style=""margin: 24px 0; padding: 16px; background-color: #f8f9fa; border-radius: 4px; border-left: 4px solid #1E40AF;"">
                <img src=""{ticket.QrCodeUrl}"" alt=""Ticket QR Code"" style=""width: 200px; height: 200px; display: block; margin: 0 auto 16px auto;"">
                <p style=""margin: 0; margin-bottom: 8px; font-size: 14px; color: #4b5563;"">
                    <strong>Event Name:</strong> {eventName}
                </p>
                <p style=""margin: 0; margin-bottom: 8px; font-size: 14px; color: #4b5563;"">
                    <strong>Ticket Name:</strong> {ticketName}
                </p>
            </div>";
            }
        });

        // Chờ tất cả các task hoàn thành và trả về list string
        var ticketHtmlList = await Task.WhenAll(ticketHtmlTasks);

        // Gộp tất cả HTML ticket block lại
        var ticketListHtml = string.Join("\n", ticketHtmlList);

        string content, subject, headerText;

        if (isVietnamese)
        {
            // Vietnamese
            subject = "Vé của bạn đã sẵn sàng! 🎟️";
            headerText = "Vé tham dự sự kiện của bạn đã sẵn sàng";
            content = $@"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Vé của bạn đã sẵn sàng! 🎟️
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Xin chào {customerName},
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Cảm ơn bạn đã mua vé! Vé của bạn hiện đã sẵn sàng. Vui lòng xem thông tin vé bên dưới.
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f3f4f6; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #1E40AF;"">
        Chi tiết đơn hàng:
    </h2>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Mã đơn hàng:</strong> {order.OrderId}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Tổng số tiền:</strong> ${order.TotalAmount}
    </p>
</div>

<div style=""margin: 32px 0;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #1E40AF;"">
        Vé của bạn:
    </h2>
    {ticketListHtml}
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #fff3cd; border-radius: 4px; border-left: 4px solid #856404;"">
    <p style=""margin: 0; font-size: 14px; color: #856404;"">
        ⚠️ Lưu ý quan trọng:
    </p>
    <ul style=""margin: 8px 0 0 0; padding-left: 20px; color: #856404;"">
        <li>Giữ mã QR an toàn và không chia sẻ với người khác</li>
        <li>Mỗi mã QR chỉ có thể sử dụng một lần</li>
        <li>Bạn cần xuất trình mã QR này tại cổng vào sự kiện</li>
        <li>Lưu hoặc in vé này để dễ dàng truy cập</li>
    </ul>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        Nếu bạn có bất kỳ câu hỏi nào hoặc cần hỗ trợ, đội ngũ hỗ trợ của chúng tôi luôn sẵn sàng giúp đỡ!
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Trân trọng,<br>Đội ngũ Veezy
    </p>
</div>";
        }
        else
        {
            // English (Default and Eng)
            subject = "Your Veezy Tickets Are Ready! 🎟️";
            headerText = "Your tickets for the event are ready";
            content = $@"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Your Tickets Are Ready! 🎟️
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Hi {customerName},
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Thank you for your purchase! Your tickets are now ready. Please find your tickets below.
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f3f4f6; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #1E40AF;"">
        Order Details:
    </h2>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Order ID:</strong> {order.OrderId}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Total Amount:</strong> ${order.TotalAmount}
    </p>
</div>

<div style=""margin: 32px 0;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #1E40AF;"">
        Your Tickets:
    </h2>
    {ticketListHtml}
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #fff3cd; border-radius: 4px; border-left: 4px solid #856404;"">
    <p style=""margin: 0; font-size: 14px; color: #856404;"">
        ⚠️ Important Notes:
    </p>
    <ul style=""margin: 8px 0 0 0; padding-left: 20px; color: #856404;"">
        <li>Keep your QR codes safe and do not share them with others</li>
        <li>Each QR code can only be used once</li>
        <li>You'll need to show these QR codes at the event entrance</li>
        <li>Save or print these tickets for easy access</li>
    </ul>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        If you have any questions or need assistance, our support team is here to help!
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Best regards,<br>The Veezy Team
    </p>
</div>";
        }

        await SendEmailAsync(customerEmail, subject, GetEmailTemplate(content, headerText));
    }

    public async Task SendWithdrawalApprovedEmailAsync(string eventManagerEmail, string eventManagerName, string eventName, decimal amount, string bankAccount, string bankAccountName, string bankName)
    {
        var language = await GetUserLanguageAsync(eventManagerEmail);
        var isVietnamese = IsVietnamese(language);

        string content, subject, headerText;

        if (isVietnamese)
        {
            // Vietnamese
            subject = "Veezy - Yêu cầu rút tiền đã được duyệt ✅";
            headerText = "Yêu cầu rút tiền của bạn đã được duyệt";
            content = $@"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #059669;"">
        Yêu cầu rút tiền đã được duyệt! ✅
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Xin chào {eventManagerName},
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Tin tuyệt vời! Yêu cầu rút tiền của bạn cho sự kiện ""{eventName}"" đã được duyệt và xử lý.
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f0fdf4; border-radius: 4px; border-left: 4px solid #059669;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #059669;"">
        Chi tiết rút tiền:
    </h2>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Sự kiện:</strong> {eventName}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Số tiền:</strong> ${amount:F2}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Tên ngân hàng:</strong> {bankName}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Tên tài khoản:</strong> {bankAccountName}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Số tài khoản:</strong> {bankAccount}
    </p>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #dbeafe; border-radius: 4px; border-left: 4px solid #3b82f6;"">
    <p style=""margin: 0; font-size: 14px; color: #1e40af;"">
        💡 Giao dịch chuyển khoản đã được xử lý đến tài khoản ngân hàng của bạn. Có thể mất 1-3 ngày làm việc để xuất hiện trong tài khoản của bạn.
    </p>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        Nếu bạn có bất kỳ câu hỏi nào về việc rút tiền hoặc không nhận được khoản thanh toán trong vòng 3 ngày làm việc, vui lòng liên hệ với đội ngũ hỗ trợ của chúng tôi.
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Trân trọng,<br>Đội ngũ Veezy
    </p>
</div>";
        }
        else
        {
            // English (Default and Eng)
            subject = "Veezy - Withdrawal Request Approved ✅";
            headerText = "Your withdrawal request has been approved";
            content = $@"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #059669;"">
        Withdrawal Request Approved! ✅
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Hi {eventManagerName},
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Great news! Your withdrawal request for event ""{eventName}"" has been approved and processed.
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f0fdf4; border-radius: 4px; border-left: 4px solid #059669;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #059669;"">
        Withdrawal Details:
    </h2>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Event:</strong> {eventName}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Amount:</strong> ${amount:F2}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Bank Name:</strong> {bankName}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Account Name:</strong> {bankAccountName}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Account Number:</strong> {bankAccount}
    </p>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #dbeafe; border-radius: 4px; border-left: 4px solid #3b82f6;"">
    <p style=""margin: 0; font-size: 14px; color: #1e40af;"">
        💡 The transfer has been processed to your bank account. It may take 1-3 business days to appear in your account.
    </p>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        If you have any questions about your withdrawal or don't receive the payment within 3 business days, please contact our support team.
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Best regards,<br>The Veezy Team
    </p>
</div>";
        }

        await SendEmailAsync(eventManagerEmail, subject, GetEmailTemplate(content, headerText));
    }

    public async Task SendWithdrawalRejectedEmailAsync(string eventManagerEmail, string eventManagerName, string eventName, decimal amount, string rejectionReason)
    {
        var language = await GetUserLanguageAsync(eventManagerEmail);
        var isVietnamese = IsVietnamese(language);

        string content, subject, headerText;

        if (isVietnamese)
        {
            // Vietnamese
            subject = "Veezy - Yêu cầu rút tiền bị từ chối ❌";
            headerText = "Yêu cầu rút tiền của bạn đã bị từ chối";
            content = $@"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #dc2626;"">
        Yêu cầu rút tiền bị từ chối ❌
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Xin chào {eventManagerName},
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Chúng tôi rất tiếc phải thông báo rằng yêu cầu rút tiền của bạn cho sự kiện ""{eventName}"" đã bị từ chối.
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #fef2f2; border-radius: 4px; border-left: 4px solid #dc2626;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #dc2626;"">
        Chi tiết rút tiền:
    </h2>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Sự kiện:</strong> {eventName}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Số tiền yêu cầu:</strong> ${amount:F2}
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #fffbeb; border-radius: 4px; border-left: 4px solid #f59e0b;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #f59e0b;"">
        Lý do từ chối:
    </h2>
    <p style=""margin: 0; color: #78716c; font-style: italic;"">
        {rejectionReason}
    </p>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #dbeafe; border-radius: 4px; border-left: 4px solid #3b82f6;"">
    <p style=""margin: 0; font-size: 14px; color: #1e40af;"">
        💡 Vui lòng xem xét lý do từ chối ở trên và giải quyết mọi vấn đề trước khi gửi yêu cầu rút tiền mới.
    </p>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        Nếu bạn có bất kỳ câu hỏi nào về việc từ chối này hoặc cần hỗ trợ, vui lòng liên hệ với đội ngũ hỗ trợ của chúng tôi.
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Trân trọng,<br>Đội ngũ Veezy
    </p>
</div>";
        }
        else
        {
            // English (Default and Eng)
            subject = "Veezy - Withdrawal Request Rejected ❌";
            headerText = "Your withdrawal request has been rejected";
            content = $@"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #dc2626;"">
        Withdrawal Request Rejected ❌
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Hi {eventManagerName},
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        We regret to inform you that your withdrawal request for event ""{eventName}"" has been rejected.
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #fef2f2; border-radius: 4px; border-left: 4px solid #dc2626;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #dc2626;"">
        Withdrawal Details:
    </h2>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Event:</strong> {eventName}
    </p>
    <p style=""margin: 0; margin-bottom: 8px; color: #4b5563;"">
        <strong>Requested Amount:</strong> ${amount:F2}
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #fffbeb; border-radius: 4px; border-left: 4px solid #f59e0b;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 18px; font-weight: 600; color: #f59e0b;"">
        Reason for Rejection:
    </h2>
    <p style=""margin: 0; color: #78716c; font-style: italic;"">
        {rejectionReason}
    </p>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #dbeafe; border-radius: 4px; border-left: 4px solid #3b82f6;"">
    <p style=""margin: 0; font-size: 14px; color: #1e40af;"">
        💡 Please review the rejection reason above and address any issues before submitting a new withdrawal request.
    </p>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        If you have any questions about this rejection or need assistance, please contact our support team.
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Best regards,<br>The Veezy Team
    </p>
</div>";
        }

        await SendEmailAsync(eventManagerEmail, subject, GetEmailTemplate(content, headerText));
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