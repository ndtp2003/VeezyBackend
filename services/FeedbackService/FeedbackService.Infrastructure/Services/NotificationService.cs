using MongoDB.Driver;
using Data.Mongo.Entities;
using FeedbackService.Application.Common;
using FeedbackService.Application.Interfaces;
using SharedPref.Enums;
using Microsoft.AspNetCore.SignalR;
using Gateway.Hubs;

namespace FeedbackService.Infrastructure.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IMongoDatabase _database;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationService(IMongoDatabase database, IHubContext<NotificationHub> hubContext)
        {
            _database = database;
            _hubContext = hubContext;
        }

        public async Task<ApiResponse<bool>> SendAdminNewReportNotificationAsync(
            string reporterId,
            string reportType,
            Guid targetId,
            string reason)
        {
            try
            {
                var accountsCollection = _database.GetCollection<Account>("Accounts");
                var notificationsCollection = _database.GetCollection<Notification>("Notifications");

                // Get reporter's username
                var reporterAccount = await accountsCollection
                    .Find(a => a.AccountId.ToString() == reporterId)
                    .FirstOrDefaultAsync();
                var reporterName = reporterAccount?.Username ?? reporterId;

                // Get all admin accounts
                var adminAccounts = await accountsCollection
                    .Find(a => a.Role == Role.Admin)
                    .ToListAsync();

                if (!adminAccounts.Any())
                {
                    return ApiResponse<bool>.Success(true, "No admin accounts found");
                }

                var title = "New Report";
                var message = $"User {reporterName} has reported a {reportType} with ID {targetId}. Reason: {reason}";
                var redirectUrl = $"/reports/{targetId}";

                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();

                foreach (var admin in adminAccounts)
                {
                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = admin.AccountId.ToString(),
                        NotificationTitle = title,
                        NotificationMessage = message,
                        NotificationType = NotificationType.AdminNewReport,
                        IsRead = false,
                        RedirectUrl = redirectUrl,
                        CreatedAt = DateTime.UtcNow
                    };

                    notifications.Add(notification);

                    // Add task to send real-time notification
                    notificationTasks.Add(_hubContext.Clients
                        .Group($"User_{admin.AccountId}")
                        .SendAsync("ReceiveNotification", notification));
                }

                // Save all notifications to database
                if (notifications.Any())
                {
                    await notificationsCollection.InsertManyAsync(notifications);
                }

                // Send all real-time notifications
                await Task.WhenAll(notificationTasks);
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification: {ex.Message}");
            }
        }
    }
} 