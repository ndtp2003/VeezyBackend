using System.Net;
using System.Net.Mail;
using IdentityService.Application.Interfaces;
using Microsoft.Extensions.Options;
using Data.Mongo;
using MongoDB.Driver;
using SharedPref.Enums;

namespace IdentityService.Infrastructure.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;
        private readonly MongoDbContext _mongoDbContext;

        public EmailService(IOptions<EmailSettings> emailSettings, MongoDbContext mongoDbContext)
        {
            _emailSettings = emailSettings.Value;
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
                // Find user by email
                var user = await _mongoDbContext.Users.Find(u => u.Email == email).FirstOrDefaultAsync();
                if (user == null) return Language.Default; // Default language if user not found

                // Find user config by userId
                var userConfig = await _mongoDbContext.UserConfigs.Find(uc => uc.UserId == user.UserId.ToString()).FirstOrDefaultAsync();
                return userConfig?.Language ?? Language.Default;
            }
            catch (Exception)
            {
                return Language.Default; // Return default on error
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
    <title>Veezy Email</title>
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

        public async Task SendVerificationEmailAsync(string email, string verificationCode)
        {
            var language = await GetUserLanguageAsync(email);
            var isVietnamese = IsVietnamese(language);

            string content, subject, headerText;

            if (isVietnamese)
            {
                // Vietnamese
                subject = "Chào mừng đến với Veezy - Xác thực email";
                headerText = "Vui lòng xác thực địa chỉ email để bắt đầu với Veezy";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Chào mừng đến với Veezy! 🎉
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Cảm ơn bạn đã đăng ký! Vui lòng xác thực địa chỉ email để bắt đầu.
    </p>
</div>

<div style=""margin: 32px 0; padding: 32px; background-color: #f3f4f6; border-radius: 4px; text-align: center;"">
    <p style=""margin: 0; margin-bottom: 8px; font-size: 14px; color: #6b7280;"">
        Mã xác thực của bạn:
    </p>
    <p style=""margin: 0; letter-spacing: 8px; font-size: 32px; font-weight: 700; color: #1E40AF;"">" 
    + verificationCode + 
    @"</p>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #fff3cd; border-radius: 4px; border-left: 4px solid #856404;"">
    <p style=""margin: 0; font-size: 14px; color: #856404;"">
        ⚠️ Mã này sẽ hết hạn sau 15 phút vì lý do bảo mật.
    </p>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; margin-bottom: 16px; font-size: 14px; color: #6b7280;"">
        Nếu bạn không tạo tài khoản với Veezy, bạn có thể bỏ qua email này.
    </p>
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        Trân trọng,<br>Đội ngũ Veezy
    </p>
</div>";
            }
            else
            {
                // English (Default and Eng)
                subject = "Welcome to Veezy - Verify Your Email";
                headerText = "Please verify your email address to get started with Veezy";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Welcome to Veezy! 🎉
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Thanks for signing up! Please verify your email address to get started.
    </p>
</div>

<div style=""margin: 32px 0; padding: 32px; background-color: #f3f4f6; border-radius: 4px; text-align: center;"">
    <p style=""margin: 0; margin-bottom: 8px; font-size: 14px; color: #6b7280;"">
        Your verification code is:
    </p>
    <p style=""margin: 0; letter-spacing: 8px; font-size: 32px; font-weight: 700; color: #1E40AF;"">" 
    + verificationCode + 
    @"</p>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #fff3cd; border-radius: 4px; border-left: 4px solid #856404;"">
    <p style=""margin: 0; font-size: 14px; color: #856404;"">
        ⚠️ This code will expire in 15 minutes for security purposes.
    </p>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; margin-bottom: 16px; font-size: 14px; color: #6b7280;"">
        If you didn't create an account with Veezy, you can safely ignore this email.
    </p>
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        Best regards,<br>The Veezy Team
    </p>
</div>";
            }

            await SendEmailAsync(email, subject, GetEmailTemplate(content, headerText));
        }

        public async Task SendPasswordResetEmailAsync(string email, string verificationCode)
        {
            var language = await GetUserLanguageAsync(email);
            var isVietnamese = IsVietnamese(language);

            string content, subject, headerText;

            if (isVietnamese)
            {
                // Vietnamese
                subject = "Veezy - Yêu cầu đặt lại mật khẩu";
                headerText = "Đặt lại mật khẩu tài khoản Veezy của bạn";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Đặt lại mật khẩu 🔐
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Chúng tôi đã nhận được yêu cầu đặt lại mật khẩu của bạn. Sử dụng mã dưới đây để hoàn tất quá trình.
    </p>
</div>

<div style=""margin: 32px 0; padding: 32px; background-color: #f3f4f6; border-radius: 4px; text-align: center;"">
    <p style=""margin: 0; margin-bottom: 8px; font-size: 14px; color: #6b7280;"">
        Mã đặt lại mật khẩu của bạn:
    </p>
    <p style=""margin: 0; letter-spacing: 8px; font-size: 32px; font-weight: 700; color: #1E40AF;"">" 
    + verificationCode + 
    @"</p>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #fff3cd; border-radius: 4px; border-left: 4px solid #856404;"">
    <p style=""margin: 0; font-size: 14px; color: #856404;"">
        ⚠️ Mã này sẽ hết hạn sau 15 phút vì lý do bảo mật.<br>
        Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bảo vệ tài khoản của bạn ngay lập tức.
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f8f9fa; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 16px; font-weight: 600; color: #374151;"">
        Mẹo bảo mật:
    </h2>
    <ul style=""margin: 0; padding-left: 24px; color: #4b5563;"">
        <li style=""margin-bottom: 8px;"">Không bao giờ chia sẻ mật khẩu hoặc mã xác thực</li>
        <li style=""margin-bottom: 8px;"">Sử dụng mật khẩu duy nhất cho tài khoản Veezy</li>
        <li style=""margin-bottom: 8px;"">Bật xác thực hai yếu tố khi có thể</li>
        <li>Liên hệ hỗ trợ nếu bạn nhận thấy hoạt động đáng ngờ</li>
    </ul>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        Trân trọng,<br>Đội ngũ Veezy
    </p>
</div>";
            }
            else
            {
                // English (Default and Eng)
                subject = "Veezy - Password Reset Request";
                headerText = "Reset your Veezy account password";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Reset Your Password 🔐
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        We received a request to reset your password. Use the code below to complete the process.
    </p>
</div>

<div style=""margin: 32px 0; padding: 32px; background-color: #f3f4f6; border-radius: 4px; text-align: center;"">
    <p style=""margin: 0; margin-bottom: 8px; font-size: 14px; color: #6b7280;"">
        Your password reset code is:
    </p>
    <p style=""margin: 0; letter-spacing: 8px; font-size: 32px; font-weight: 700; color: #1E40AF;"">" 
    + verificationCode + 
    @"</p>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #fff3cd; border-radius: 4px; border-left: 4px solid #856404;"">
    <p style=""margin: 0; font-size: 14px; color: #856404;"">
        ⚠️ This code will expire in 15 minutes for security purposes.<br>
        If you didn't request this reset, please secure your account immediately.
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f8f9fa; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 16px; font-weight: 600; color: #374151;"">
        Security Tips:
    </h2>
    <ul style=""margin: 0; padding-left: 24px; color: #4b5563;"">
        <li style=""margin-bottom: 8px;"">Never share your password or verification code</li>
        <li style=""margin-bottom: 8px;"">Use a unique password for your Veezy account</li>
        <li style=""margin-bottom: 8px;"">Enable two-factor authentication when available</li>
        <li>Contact support if you notice any suspicious activity</li>
    </ul>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        Best regards,<br>The Veezy Team
    </p>
</div>";
            }

            await SendEmailAsync(email, subject, GetEmailTemplate(content, headerText));
        }

        public async Task SendWelcomeEmailAsync(string email, string fullName)
        {
            var language = await GetUserLanguageAsync(email);
            var isVietnamese = IsVietnamese(language);

            string content, subject, headerText;

            if (isVietnamese)
            {
                // Vietnamese
                subject = "Chào mừng đến với Veezy! 🎉";
                headerText = "Chào mừng đến với Veezy - Tài khoản của bạn đã được kích hoạt";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Chào mừng đến với Veezy! 🎉
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Xin chào " + fullName + @",
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Cảm ơn bạn đã xác thực địa chỉ email. Tài khoản của bạn đã được kích hoạt đầy đủ và sẵn sàng sử dụng!
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f8f9fa; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 16px; font-weight: 600; color: #374151;"">
        Bắt đầu với Veezy:
    </h2>
    <ul style=""margin: 0; padding-left: 24px; color: #4b5563;"">
        <li style=""margin-bottom: 8px;"">Hoàn thiện hồ sơ của bạn</li>
        <li style=""margin-bottom: 8px;"">Khám phá các sự kiện sắp tới</li>
        <li style=""margin-bottom: 8px;"">Kết nối với các thành viên khác</li>
        <li>Xem nội dung nổi bật của chúng tôi</li>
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
                subject = "Welcome to Veezy! 🎉";
                headerText = "Welcome to Veezy - Your account is now active";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Welcome to Veezy! 🎉
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Hi " + fullName + @",
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Thank you for verifying your email address. Your account is now fully activated and ready to use!
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f8f9fa; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 16px; font-weight: 600; color: #374151;"">
        Get Started with Veezy:
    </h2>
    <ul style=""margin: 0; padding-left: 24px; color: #4b5563;"">
        <li style=""margin-bottom: 8px;"">Complete your profile</li>
        <li style=""margin-bottom: 8px;"">Explore upcoming events</li>
        <li style=""margin-bottom: 8px;"">Connect with other members</li>
        <li>Check out our featured content</li>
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

            await SendEmailAsync(email, subject, GetEmailTemplate(content, headerText));
        }

        public async Task SendWelcomeEmailToCollaboratorAsync(string email, string fullName)
        {
            var language = await GetUserLanguageAsync(email);
            var isVietnamese = IsVietnamese(language);

            string content, subject, headerText;

            if (isVietnamese)
            {
                // Vietnamese
                subject = "Chào mừng đến với Veezy! 🎉";
                headerText = "Chào mừng đến với Veezy - Tài khoản của bạn đã được kích hoạt";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Chào mừng đến với Veezy! 🎉
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Xin chào " + fullName + @",
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Cảm ơn bạn đã xác thực địa chỉ email. Tài khoản của bạn đã được kích hoạt đầy đủ và sẵn sàng sử dụng!
    </p>
<p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Vui lòng liên hệ với Quản lý Sự kiện của bạn để lấy mật khẩu!
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f8f9fa; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 16px; font-weight: 600; color: #374151;"">
        Bắt đầu với Veezy:
    </h2>
    <ul style=""margin: 0; padding-left: 24px; color: #4b5563;"">
        <li style=""margin-bottom: 8px;"">Hoàn thiện hồ sơ của bạn</li>
        <li style=""margin-bottom: 8px;"">Khám phá các sự kiện sắp tới</li>
        <li style=""margin-bottom: 8px;"">Kết nối với các thành viên khác</li>
        <li>Xem nội dung nổi bật của chúng tôi</li>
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
                subject = "Welcome to Veezy! 🎉";
                headerText = "Welcome to Veezy - Your account is now active";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Welcome to Veezy! 🎉
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Hi " + fullName + @",
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Thank you for verifying your email address. Your account is now fully activated and ready to use!
    </p>
<p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Please contact with your Event Manager to get your Password!
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f8f9fa; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 16px; font-weight: 600; color: #374151;"">
        Get Started with Veezy:
    </h2>
    <ul style=""margin: 0; padding-left: 24px; color: #4b5563;"">
        <li style=""margin-bottom: 8px;"">Complete your profile</li>
        <li style=""margin-bottom: 8px;"">Explore upcoming events</li>
        <li style=""margin-bottom: 8px;"">Connect with other members</li>
        <li>Check out our featured content</li>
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

            await SendEmailAsync(email, subject, GetEmailTemplate(content, headerText));
        }

        public async Task SendPasswordChangeNotificationAsync(string email, string fullName, bool isReset)
        {
            var language = await GetUserLanguageAsync(email);
            var isVietnamese = IsVietnamese(language);

            string content, subject, headerText;

            if (isVietnamese)
            {
                // Vietnamese
                subject = "Veezy - Thông báo thay đổi mật khẩu";
                headerText = "Mật khẩu tài khoản Veezy của bạn đã được thay đổi";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Mật khẩu đã được thay đổi thành công 🔐
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Xin chào " + fullName + @",
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">" +
            (isReset ? 
                "Mật khẩu của bạn đã được đặt lại thành công. Bây giờ bạn có thể đăng nhập bằng mật khẩu mới." :
                "Mật khẩu của bạn đã được thay đổi thành công theo yêu cầu.") + @"
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f8f9fa; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 16px; font-weight: 600; color: #374151;"">
        Mẹo bảo mật:
    </h2>
    <ul style=""margin: 0; padding-left: 24px; color: #4b5563;"">
        <li style=""margin-bottom: 8px;"">Không bao giờ chia sẻ mật khẩu với bất kỳ ai</li>
        <li style=""margin-bottom: 8px;"">Sử dụng mật khẩu duy nhất cho tài khoản Veezy</li>
        <li style=""margin-bottom: 8px;"">Bật xác thực hai yếu tố khi có thể</li>
        <li>Liên hệ hỗ trợ ngay lập tức nếu bạn không thực hiện thay đổi này</li>
    </ul>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #fff3cd; border-radius: 4px; border-left: 4px solid #856404;"">
    <p style=""margin: 0; font-size: 14px; color: #856404;"">
        ⚠️ Nếu bạn không khởi tạo việc thay đổi mật khẩu này, vui lòng liên hệ với đội ngũ hỗ trợ của chúng tôi ngay lập tức.
    </p>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        Vì lý do bảo mật, bạn có thể cần đăng nhập lại trên các thiết bị của mình.
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Trân trọng,<br>Đội ngũ Veezy
    </p>
</div>";
            }
            else
            {
                // English (Default and Eng)
                subject = "Veezy - Password Change Notification";
                headerText = "Your Veezy account password has been changed";
                content = @"<div style=""text-align: center;"">
    <h1 style=""margin-bottom: 16px; font-size: 24px; font-weight: 600; color: #000000;"">
        Password Changed Successfully 🔐
    </h1>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">
        Hi " + fullName + @",
    </p>
    <p style=""margin: 0; margin-bottom: 24px; color: #374151;"">" +
            (isReset ? 
                "Your password has been successfully reset. You can now log in with your new password." :
                "Your password has been successfully changed as requested.") + @"
    </p>
</div>

<div style=""margin: 32px 0; padding: 24px; background-color: #f8f9fa; border-radius: 4px;"">
    <h2 style=""margin: 0; margin-bottom: 16px; font-size: 16px; font-weight: 600; color: #374151;"">
        Security Tips:
    </h2>
    <ul style=""margin: 0; padding-left: 24px; color: #4b5563;"">
        <li style=""margin-bottom: 8px;"">Never share your password with anyone</li>
        <li style=""margin-bottom: 8px;"">Use a unique password for your Veezy account</li>
        <li style=""margin-bottom: 8px;"">Enable two-factor authentication when available</li>
        <li>Contact support immediately if you didn't make this change</li>
    </ul>
</div>

<div style=""margin: 32px 0; padding: 16px; background-color: #fff3cd; border-radius: 4px; border-left: 4px solid #856404;"">
    <p style=""margin: 0; font-size: 14px; color: #856404;"">
        ⚠️ If you did not initiate this password change, please contact our support team immediately.
    </p>
</div>

<div style=""margin-top: 32px; padding-top: 32px; border-top: 1px solid #e5e7eb;"">
    <p style=""margin: 0; font-size: 14px; color: #6b7280;"">
        For security reasons, you may need to log in again on your devices.
    </p>
    <p style=""margin: 0; margin-top: 16px; font-size: 14px; color: #6b7280;"">
        Best regards,<br>The Veezy Team
    </p>
</div>";
            }

            await SendEmailAsync(email, subject, GetEmailTemplate(content, headerText));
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
} 