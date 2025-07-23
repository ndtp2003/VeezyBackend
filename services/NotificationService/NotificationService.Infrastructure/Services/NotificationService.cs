using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using NotificationService.Application.Common;
using NotificationService.Application.DTOs.Responses;
using NotificationService.Application.Interfaces;
using SharedPref.Enums;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;
using IdentityService.Application.Interfaces;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace NotificationService.Infrastructure.Services
{
    public class NotificationServiceImpl : INotificationService
    {
        private readonly MongoDbContext _mongoDbContext;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly IFollowRepository _followRepository;
        private readonly Channel<NotificationBatch> _notificationQueue;
        private readonly SemaphoreSlim _processingLock = new SemaphoreSlim(1, 1);
        private readonly IServiceProvider _serviceProvider;
        private readonly INotificationEmailService _notificationEmailService;
        private const int DefaultBatchSize = 200;

        public NotificationServiceImpl(
            MongoDbContext mongoDbContext,
            IHubContext<NotificationHub> hubContext,
            IFollowRepository followRepository,
            IServiceProvider serviceProvider,
            INotificationEmailService notificationEmailService)
        {
            _mongoDbContext = mongoDbContext;
            _hubContext = hubContext;
            _followRepository = followRepository;
            _serviceProvider = serviceProvider;
            _notificationEmailService = notificationEmailService;
            
            // Create an unbounded channel for notification batches
            _notificationQueue = Channel.CreateUnbounded<NotificationBatch>(new UnboundedChannelOptions 
            { 
                SingleReader = true,
                SingleWriter = false
            });

            // Start the background processor
            _ = ProcessNotificationQueueAsync();
        }

        public async Task<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>> GetUserNotificationsAsync(string userId, int page, int pageSize)
        {
            try
            {
                var filter = Builders<Notification>.Filter.Eq(n => n.UserId, userId);
                var totalItems = await _mongoDbContext.Notifications.CountDocumentsAsync(filter);
                var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
                var skip = (page - 1) * pageSize;

                var notifications = await _mongoDbContext.Notifications
                    .Find(filter)
                    .Sort(Builders<Notification>.Sort.Descending(n => n.CreatedAt))
                    .Skip(skip)
                    .Limit(pageSize)
                    .ToListAsync();

                var notificationDtos = notifications.Select(NotificationResponseDto.FromEntity).ToList();

                var paginatedResponse = new PaginatedResponseDto<NotificationResponseDto>
                {
                    Items = notificationDtos,
                    TotalItems = (int)totalItems,
                    TotalPages = totalPages,
                    CurrentPage = page,
                    HasNextPage = page < totalPages,
                    HasPreviousPage = page > 1
                };

                return ApiResponse<PaginatedResponseDto<NotificationResponseDto>>.Success(paginatedResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NotificationResponseDto>>.Fail(500, "An error occurred while retrieving notifications.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>> GetAllNotificationsAsync(int page, int pageSize)
        {
            try
            {
                var totalItems = await _mongoDbContext.Notifications.CountDocumentsAsync(Builders<Notification>.Filter.Empty);
                var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
                var skip = (page - 1) * pageSize;

                var notifications = await _mongoDbContext.Notifications
                    .Find(Builders<Notification>.Filter.Empty)
                    .Sort(Builders<Notification>.Sort.Descending(n => n.CreatedAt))
                    .Skip(skip)
                    .Limit(pageSize)
                    .ToListAsync();

                var notificationDtos = notifications.Select(NotificationResponseDto.FromEntity).ToList();

                var paginatedResponse = new PaginatedResponseDto<NotificationResponseDto>
                {
                    Items = notificationDtos,
                    TotalItems = (int)totalItems,
                    TotalPages = totalPages,
                    CurrentPage = page,
                    HasNextPage = page < totalPages,
                    HasPreviousPage = page > 1
                };

                return ApiResponse<PaginatedResponseDto<NotificationResponseDto>>.Success(paginatedResponse);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<NotificationResponseDto>>.Fail(500, "An error occurred while retrieving notifications.");
            }
        }

        // Helper: Convert accountId (Guid/string) to userId (string)
        private async Task<string?> ConvertAccountIdToUserIdAsync(object accountId)
        {
            if (accountId is Guid guid)
            {
                var user = await _followRepository.GetUserByAccountIdAsync(guid);
                return user?.UserId.ToString();
            }
            if (accountId is string str && Guid.TryParse(str, out var guid2))
            {
                var user = await _followRepository.GetUserByAccountIdAsync(guid2);
                return user?.UserId.ToString();
            }
            return null;
        }

        // Helper: Convert userId (string) to accountId (string)
        private async Task<string?> ConvertUserIdToAccountIdAsync(string userId)
        {
            try
            {
                if (Guid.TryParse(userId, out var userGuid))
                {
                    var user = await _mongoDbContext.Users.Find(u => u.UserId == userGuid).FirstOrDefaultAsync();
                    return user?.AccountId;
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ConvertUserIdToAccountIdAsync] Error: {ex.Message}");
                return null;
            }
        }

        // Helper: Check if account is admin by accountId
        private async Task<bool> IsAccountAdminAsync(string accountId)
        {
            try
            {
                if (Guid.TryParse(accountId, out var accountGuid))
                {
                    var account = await _mongoDbContext.Accounts.Find(a => a.AccountId == accountGuid).FirstOrDefaultAsync();
                    return account?.Role == SharedPref.Enums.Role.Admin;
                }
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[IsAccountAdminAsync] Error: {ex.Message}");
                return false;
            }
        }

        public async Task<ApiResponse<bool>> SendEventManagerNotificationAsync(
            Guid eventManagerAccountId,
            string title,
            string message,
            NotificationType notificationType,
            string? redirectUrl = null)
        {
            try
            {
                // Convert eventManagerAccountId to userId
                var eventManagerUser = await _followRepository.GetUserByAccountIdAsync(eventManagerAccountId);
                if (eventManagerUser == null)
                {
                    return ApiResponse<bool>.Success(true, "Event manager not found");
                }

                // Get all active followers of the event manager using userId
                var followers = await _followRepository.GetFollowersByEventManagerUserIdAsync(eventManagerUser.UserId);
                if (!followers.Any())
                {
                    return ApiResponse<bool>.Success(true, "No active followers found");
                }

                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();

                foreach (var follow in followers)
                {
                    // Get follower user to get userId for notification
                    var followerUser = await _followRepository.GetUserByUserIdAsync(follow.FollowerId);
                    if (followerUser == null) continue;

                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = followerUser.UserId.ToString(), // Dùng userId thực sự (string)
                        NotificationTitle = title,
                        NotificationMessage = message,
                        NotificationType = notificationType,
                        IsRead = false,
                        RedirectUrl = redirectUrl,
                        CreatedAt = DateTime.UtcNow
                    };

                    notifications.Add(notification);

                    // Add task to send real-time notification using userId for SignalR
                    notificationTasks.Add(_hubContext.Clients
                        .Group($"User_{followerUser.UserId.ToString()}")
                        .SendAsync("ReceiveNotification", notification));
                }

                // Save all notifications to database
                if (notifications.Any())
                {
                    await _mongoDbContext.Notifications.InsertManyAsync(notifications);
                }

                // Send all real-time notifications
                await Task.WhenAll(notificationTasks);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notifications: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendEventManagerNewPostNotificationAsync(
            Guid eventManagerAccountId,
            string postTitle,
            Guid postId)
        {
            var eventManagerUser = await _followRepository.GetUserByAccountIdAsync(eventManagerAccountId);
            var eventManagerName = !string.IsNullOrEmpty(eventManagerUser?.FullName) ? eventManagerUser.FullName : eventManagerUser?.AccountId ?? eventManagerAccountId.ToString();

            var title = "New Post";
            var message = $"Event manager {eventManagerName} has created a new post: {postTitle}";
            var redirectUrl = $"/posts/{postId}";

            return await SendEventManagerNotificationAsync(
                eventManagerAccountId,
                title,
                message,
                NotificationType.EventManagerNewPost,
                redirectUrl);
        }

        public async Task<ApiResponse<bool>> SendEventManagerNewEventNotificationAsync(
            Guid eventManagerAccountId,
            string eventName,
            Guid eventId)
        {
            var eventManagerUser = await _followRepository.GetUserByAccountIdAsync(eventManagerAccountId);
            var eventManagerName = !string.IsNullOrEmpty(eventManagerUser?.FullName) ? eventManagerUser.FullName : eventManagerUser?.AccountId ?? eventManagerAccountId.ToString();

            var title = "New Event Created";
            var message = $"Event manager {eventManagerName} has created a new event: {eventName}";
            var redirectUrl = $"/events/{eventId}";

            return await SendEventManagerNotificationAsync(
                eventManagerAccountId,
                title,
                message,
                NotificationType.EventManagerNewEvent,
                redirectUrl);
        }

        public async Task<ApiResponse<bool>> SendEventManagerUpdateEventNotificationAsync(
            Guid eventManagerAccountId,
            string eventName,
            Guid eventId)
        {
            var title = "Event Updated";
            var message = $"Event manager has updated the event: {eventName}";
            var redirectUrl = $"/events/{eventId}";

            return await SendEventManagerNotificationAsync(
                eventManagerAccountId,
                title,
                message,
                NotificationType.EventManagerUpdateEvent,
                redirectUrl);
        }

        public async Task<ApiResponse<bool>> SendAdminNewEventNotificationAsync(
            string eventName,
            Guid eventId,
            string createdByAccountId)
        {
            try
            {
                // Convert createdByAccountId sang userId
                var eventManagerUser = await ConvertAccountIdToUserIdAsync(createdByAccountId);
                // Lấy username từ User collection
                var userObj = eventManagerUser != null ? await _mongoDbContext.Users.Find(u => u.UserId.ToString() == eventManagerUser).FirstOrDefaultAsync() : null;
                var eventManagerName = userObj?.FullName ?? eventManagerUser ?? createdByAccountId;

                var title = "New Event Pending Approval";
                var message = $"Event manager {eventManagerName} has created a new event: {eventName}";

                // Create admin notification instead of regular notification
                var adminNotification = new AdminNotification
                {
                    NotificationId = Guid.NewGuid(),
                    Title = title,
                    Message = message,
                    Type = AdminNotificationType.NewEvent,
                    TargetId = eventId.ToString(),
                    TargetType = AdminNotificationTargetType.Event,
                    SenderId = createdByAccountId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    Username = userObj?.FullName
                };

                await _mongoDbContext.AdminNotifications.InsertOneAsync(adminNotification);

                // Send real-time notification to Admins group instead of individual users
                await _hubContext.Clients.Group("Admins").SendAsync("ReceiveAdminNotification", adminNotification);
                
                Console.WriteLine($"[NotificationService] Sent admin notification to Admins group: {title}");

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending admin notification: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendNotificationToUsersAsync(
            IEnumerable<string> accountIds,
            string title,
            string message,
            NotificationType notificationType,
            string? redirectUrl = null)
        {
            try
            {
                if (!accountIds.Any())
                {
                    return ApiResponse<bool>.Success(true, "No users to send notifications to");
                }

                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();

                foreach (var accountId in accountIds.Distinct())
                {
                    var user = await ConvertAccountIdToUserIdAsync(accountId);
                    if (user == null) continue;
                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = user,
                        NotificationTitle = title,
                        NotificationMessage = message,
                        NotificationType = notificationType,
                        IsRead = false,
                        RedirectUrl = redirectUrl,
                        CreatedAt = DateTime.UtcNow
                    };
                    notifications.Add(notification);
                    notificationTasks.Add(_hubContext.Clients
                        .Group($"User_{user}")
                        .SendAsync("ReceiveNotification", notification));
                }

                // Save all notifications to database
                if (notifications.Any())
                {
                    await _mongoDbContext.Notifications.InsertManyAsync(notifications);
                }

                // Send all real-time notifications
                await Task.WhenAll(notificationTasks);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notifications: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendNotificationToUserAsync(
            string accountId,
            string title,
            string message,
            NotificationType notificationType,
            string? redirectUrl = null)
        {
            try
            {
                var user = await ConvertAccountIdToUserIdAsync(accountId);
                if (user == null)
                {
                    return ApiResponse<bool>.Fail(404, "User not found for notification");
                }
                // Lấy username từ User collection
                var userObj = await _mongoDbContext.Users.Find(u => u.UserId.ToString() == user).FirstOrDefaultAsync();
                var username = userObj?.FullName;
                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = user,
                    NotificationTitle = title,
                    NotificationMessage = message,
                    NotificationType = notificationType,
                    IsRead = false,
                    RedirectUrl = redirectUrl,
                    CreatedAt = DateTime.UtcNow,
                    Username = username
                };

                // Save notification to database
                await _mongoDbContext.Notifications.InsertOneAsync(notification);

                // Send real-time notification
                await _hubContext.Clients.Group($"User_{user}").SendAsync("ReceiveNotification", notification);

                return ApiResponse<bool>.Success(true, "Notification sent successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendAssignedNotificationAsync(
            string accountId,
            string title,
            string message,
            NotificationType notificationType,
            string? redirectUrl = null)
        {
            try
            {
                var user = await ConvertAccountIdToUserIdAsync(accountId);
                if (user == null)
                {
                    return ApiResponse<bool>.Fail(404, "User not found for notification");
                }
                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = user,
                    NotificationTitle = title,
                    NotificationMessage = message,
                    NotificationType = notificationType,
                    IsRead = false,
                    RedirectUrl = redirectUrl,
                    CreatedAt = DateTime.UtcNow
                };

                // Save notification to database
                await _mongoDbContext.Notifications.InsertOneAsync(notification);

                // Send real-time notification
                await _hubContext.Clients
                    .Group($"User_{user}")
                    .SendAsync("ReceiveNotification", notification);

                return ApiResponse<bool>.Success(true, "Notification sent successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification: {ex.Message}");
            }
        }

        // Helper method to send notifications to multiple users with custom message for each user
        public async Task<ApiResponse<bool>> SendCustomNotificationsToUsersAsync(
            IEnumerable<(string userId, string title, string message)> userNotifications,
            NotificationType notificationType,
            string? redirectUrl = null)
        {
            try
            {
                if (!userNotifications.Any())
                {
                    return ApiResponse<bool>.Success(true, "No users to send notifications to");
                }

                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();

                foreach (var (userId, title, message) in userNotifications)
                {
                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = userId,
                        NotificationTitle = title,
                        NotificationMessage = message,
                        NotificationType = notificationType,
                        IsRead = false,
                        RedirectUrl = redirectUrl,
                        CreatedAt = DateTime.UtcNow
                    };

                    notifications.Add(notification);

                    // Add task to send real-time notification
                    notificationTasks.Add(_hubContext.Clients
                        .Group($"User_{userId}")
                        .SendAsync("ReceiveNotification", notification));
                }

                // Save all notifications to database in batches of 100
                const int batchSize = 100;
                for (int i = 0; i < notifications.Count; i += batchSize)
                {
                    var batch = notifications.Skip(i).Take(batchSize);
                    await _mongoDbContext.Notifications.InsertManyAsync(batch);
                }

                // Send all real-time notifications
                await Task.WhenAll(notificationTasks);

                return ApiResponse<bool>.Success(true, $"Successfully sent notifications to {notifications.Count} users");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notifications: {ex.Message}");
            }
        }

        public async Task<ApiResponse<List<string>>> QueueNotificationBatchAsync(
            IEnumerable<string> userIds,
            string title,
            string message,
            NotificationType notificationType,
            string? senderId = null,
            string? senderName = null,
            int batchSize = DefaultBatchSize)
        {
            try
            {
                var distinctUserIds = userIds.Distinct().ToList();
                if (!distinctUserIds.Any())
                {
                    return ApiResponse<List<string>>.Success(new List<string>(), "No users to send notifications to");
                }

                var batchIds = new List<string>();
                var batches = distinctUserIds.Chunk(batchSize);
                foreach (var userBatch in batches)
                {
                    var batch = new NotificationBatch
                    {
                        BatchId = Guid.NewGuid().ToString(),
                        Status = NotificationBatchStatus.Queued,
                        TotalUsers = userBatch.Count(),
                        ProcessedUsers = 0,
                        FailedUsers = 0,
                        BatchSize = batchSize,
                        NotificationType = notificationType,
                        Title = title,
                        Message = message,
                        SenderId = senderId,
                        SenderName = senderName,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow,
                        UserIds = userBatch.ToList() // Thêm trường này vào NotificationBatch
                    };
                    await _mongoDbContext.NotificationBatches.InsertOneAsync(batch);
                    await _notificationQueue.Writer.WriteAsync(batch);
                    batchIds.Add(batch.BatchId);
                }
                return ApiResponse<List<string>>.Success(batchIds, batchIds.Count == 1 ? "Notification batch queued successfully" : $"{batchIds.Count} notification batches queued successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<List<string>>.Fail(500, $"Error queueing notification batch: {ex.Message}");
            }
        }

        public async Task<ApiResponse<string>> QueueCustomNotificationBatchAsync(
            IEnumerable<(string userId, string title, string message)> userNotifications,
            NotificationType notificationType,
            string? redirectUrl = null,
            int batchSize = DefaultBatchSize)
        {
            try
            {
                var notifications = userNotifications.ToList();
                if (!notifications.Any())
                {
                    return ApiResponse<string>.Success("", "No notifications to send");
                }

                var batch = new NotificationBatch
                {
                    BatchId = Guid.NewGuid().ToString(),
                    Status = NotificationBatchStatus.Queued,
                    TotalUsers = notifications.Count,
                    ProcessedUsers = 0,
                    FailedUsers = 0,
                    BatchSize = batchSize,
                    NotificationType = notificationType,
                    Title = "Custom Notifications", // This will be overridden by custom notifications
                    Message = "Custom Notifications", // This will be overridden by custom notifications
                    RedirectUrl = redirectUrl,
                    CustomNotifications = notifications.Select(n => new CustomNotification
                    {
                        UserId = n.userId,
                        Title = n.title,
                        Message = n.message
                    }).ToList(),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                // Save batch information to database
                await _mongoDbContext.NotificationBatches.InsertOneAsync(batch);

                // Queue the batch for processing
                await _notificationQueue.Writer.WriteAsync(batch);

                return ApiResponse<string>.Success(batch.BatchId, "Custom notification batch queued successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<string>.Fail(500, $"Error queueing custom notification batch: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> ProcessNotificationBatchAsync(string batchId)
        {
            try
            {
                var batch = await _mongoDbContext.NotificationBatches
                    .Find(b => b.BatchId == batchId)
                    .FirstOrDefaultAsync();

                if (batch == null)
                {
                    return ApiResponse<bool>.Fail(404, "Notification batch not found");
                }

                if (batch.Status == NotificationBatchStatus.Processing)
                {
                    return ApiResponse<bool>.Success(true, "Batch is already being processed");
                }

                if (batch.Status == NotificationBatchStatus.Completed)
                {
                    return ApiResponse<bool>.Success(true, "Batch has already been processed");
                }

                // Queue the batch for processing
                await _notificationQueue.Writer.WriteAsync(batch);

                return ApiResponse<bool>.Success(true, "Batch queued for processing");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error processing notification batch: {ex.Message}");
            }
        }

        private async Task ProcessNotificationQueueAsync()
        {
            try
            {
                await foreach (var batch in _notificationQueue.Reader.ReadAllAsync())
                {
                    try
                    {
                        // Update batch status to processing
                        await UpdateBatchStatusAsync(batch.BatchId, NotificationBatchStatus.Processing);

                        if (batch.CustomNotifications != null)
                        {
                            await ProcessCustomNotificationBatchAsync(batch);
                        }
                        else
                        {
                            await ProcessStandardNotificationBatchAsync(batch);
                        }

                        // Update batch status to completed
                        await UpdateBatchStatusAsync(batch.BatchId, NotificationBatchStatus.Completed);
                    }
                    catch (Exception ex)
                    {
                        await UpdateBatchStatusAsync(batch.BatchId, NotificationBatchStatus.Failed, ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                // Handle any exceptions that occur in the notification queue processor
            }
        }

        private async Task ProcessStandardNotificationBatchAsync(NotificationBatch batch)
        {
            var userIds = await GetUserIdsForBatchAsync(batch);
            var batches = userIds.Chunk(batch.BatchSize);

            foreach (var userBatch in batches)
            {
                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();

                foreach (var userId in userBatch)
                {
                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = userId,
                        NotificationTitle = batch.Title,
                        NotificationMessage = batch.Message,
                        NotificationType = batch.NotificationType,
                        IsRead = false,
                        RedirectUrl = batch.RedirectUrl,
                        SenderId = batch.SenderId,
                        SenderName = batch.SenderName,
                        CreatedAt = DateTime.UtcNow
                    };

                    notifications.Add(notification);

                    // Add task to send real-time notification
                    notificationTasks.Add(_hubContext.Clients
                        .Group($"User_{userId}")
                        .SendAsync("ReceiveNotification", notification));
                }

                try
                {
                    // Save notifications to database
                    if (notifications.Any())
                    {
                        await _mongoDbContext.Notifications.InsertManyAsync(notifications);
                    }

                    // Send real-time notifications
                    await Task.WhenAll(notificationTasks);

                    // Update progress
                    batch.ProcessedUsers += userBatch.Length;
                    await UpdateBatchProgressAsync(batch.BatchId, batch.ProcessedUsers, batch.FailedUsers);

                    // Add a small delay between batches to prevent overwhelming the system
                    await Task.Delay(100);
                }
                catch (Exception ex)
                {
                    batch.FailedUsers += userBatch.Length;
                    await UpdateBatchProgressAsync(batch.BatchId, batch.ProcessedUsers, batch.FailedUsers);
                }
            }
        }

        private async Task ProcessCustomNotificationBatchAsync(NotificationBatch batch)
        {
            if (batch.CustomNotifications == null) return;

            var batches = batch.CustomNotifications.Chunk(batch.BatchSize);

            foreach (var notificationBatch in batches)
            {
                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();

                foreach (var customNotification in notificationBatch)
                {
                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = customNotification.UserId,
                        NotificationTitle = customNotification.Title,
                        NotificationMessage = customNotification.Message,
                        NotificationType = batch.NotificationType,
                        IsRead = false,
                        RedirectUrl = batch.RedirectUrl,
                        CreatedAt = DateTime.UtcNow,
                        SenderId = batch.SenderId,
                        SenderName = batch.SenderName
                    };

                    notifications.Add(notification);

                    // Add task to send real-time notification
                    notificationTasks.Add(_hubContext.Clients
                        .Group($"User_{customNotification.UserId}")
                        .SendAsync("ReceiveNotification", notification));
                }

                try
                {
                    // Save notifications to database
                    if (notifications.Any())
                    {
                        await _mongoDbContext.Notifications.InsertManyAsync(notifications);
                    }

                    // Send real-time notifications
                    await Task.WhenAll(notificationTasks);

                    // Update progress
                    batch.ProcessedUsers += notificationBatch.Length;
                    await UpdateBatchProgressAsync(batch.BatchId, batch.ProcessedUsers, batch.FailedUsers);

                    // Add a small delay between batches to prevent overwhelming the system
                    await Task.Delay(100);
                }
                catch (Exception ex)
                {
                    batch.FailedUsers += notificationBatch.Length;
                    await UpdateBatchProgressAsync(batch.BatchId, batch.ProcessedUsers, batch.FailedUsers);
                }
            }
        }

        private async Task<List<string>> GetUserIdsForBatchAsync(NotificationBatch batch)
        {
            return batch.UserIds ?? new List<string>();
        }

        private async Task UpdateBatchStatusAsync(string batchId, NotificationBatchStatus status, string? error = null)
        {
            var update = Builders<NotificationBatch>.Update
                .Set(b => b.Status, status)
                .Set(b => b.UpdatedAt, DateTime.UtcNow);

            if (error != null)
            {
                update = update.Set(b => b.Error, error);
            }

            await _mongoDbContext.NotificationBatches.UpdateOneAsync(
                b => b.BatchId == batchId,
                update);
        }

        private async Task UpdateBatchProgressAsync(string batchId, int processedUsers, int failedUsers)
        {
            await _mongoDbContext.NotificationBatches.UpdateOneAsync(
                b => b.BatchId == batchId,
                Builders<NotificationBatch>.Update
                    .Set(b => b.ProcessedUsers, processedUsers)
                    .Set(b => b.FailedUsers, failedUsers)
                    .Set(b => b.UpdatedAt, DateTime.UtcNow));
        }

        public async Task<ApiResponse<bool>> SendEventApprovalNotificationAsync(
            string eventManagerId,
            string eventName,
            Guid eventId,
            bool isApproved,
            string? rejectionReason = null)
        {
            try
            {
                var title = isApproved ? "Event Approved" : "Event Rejected";
                var message = isApproved 
                    ? $"Your event '{eventName}' has been approved by admin"
                    : $"Your event '{eventName}' has been rejected by admin. Reason: {rejectionReason ?? "No reason provided"}";
                var redirectUrl = $"/events/{eventId}";
                var notificationType = isApproved 
                    ? NotificationType.EventApprovedByAdmin 
                    : NotificationType.EventRejectedByAdmin;

                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = eventManagerId,
                    NotificationTitle = title,
                    NotificationMessage = message,
                    NotificationType = notificationType,
                    IsRead = false,
                    RedirectUrl = redirectUrl,
                    CreatedAt = DateTime.UtcNow
                };

                // Save notification to database
                await _mongoDbContext.Notifications.InsertOneAsync(notification);

                // Send real-time notification
                await _hubContext.Clients
                    .Group($"User_{eventManagerId}")
                    .SendAsync("ReceiveNotification", notification);

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendWithdrawalRequestNotificationAsync(
            string eventManagerId,
            string eventName,
            Guid eventId,
            decimal amount)
        {
            try
            {
                var title = "Withdrawal Request Submitted";
                var message = $"Your withdrawal request for {amount:C} VND from event '{eventName}' has been submitted and is pending admin approval.";
                var redirectUrl = $"/events/{eventId}/fund";
                var notificationType = NotificationType.WithdrawalRequested;

                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = eventManagerId,
                    NotificationTitle = title,
                    NotificationMessage = message,
                    NotificationType = notificationType,
                    IsRead = false,
                    RedirectUrl = redirectUrl,
                    CreatedAt = DateTime.UtcNow
                };

                // Save notification to database
                await _mongoDbContext.Notifications.InsertOneAsync(notification);

                // Send real-time notification
                await _hubContext.Clients
                    .Group($"User_{eventManagerId}")
                    .SendAsync("ReceiveNotification", notification);

                // Also notify all admins about the new withdrawal request (AdminNotification)
                var adminAccounts = await _mongoDbContext.Accounts
                    .Find(a => a.Role == SharedPref.Enums.Role.Admin && a.IsActive)
                    .ToListAsync();

                var adminNotification = new AdminNotification
                {
                    NotificationId = Guid.NewGuid(),
                    Title = "New Withdrawal Request",
                    Message = $"Event manager requested withdrawal of {amount:C} VND from event '{eventName}'. Please review and approve/reject.",
                    Type = AdminNotificationType.PaymentIssue,
                    TargetId = eventId.ToString(),
                    TargetType = AdminNotificationTargetType.Event,
                    SenderId = eventManagerId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                await _mongoDbContext.AdminNotifications.InsertOneAsync(adminNotification);

                // Send real-time notification to Admins group
                await _hubContext.Clients.Group("Admins").SendAsync("ReceiveAdminNotification", adminNotification);
                
                Console.WriteLine($"[SendAdminWithdrawalRequestNotificationAsync] Sent admin notification to Admins group");

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending withdrawal request notification: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendWithdrawalApprovalNotificationAsync(
            string eventManagerId,
            string eventName,
            Guid eventId,
            decimal amount,
            bool isApproved,
            string? notes = null)
        {
            try
            {
                var title = isApproved ? "Withdrawal Approved" : "Withdrawal Rejected";
                var message = isApproved
                    ? $"Your withdrawal request for {amount:C} VND from event '{eventName}' has been approved. The money will be transferred to your bank account soon."
                    : $"Your withdrawal request for {amount:C} VND from event '{eventName}' has been rejected. Reason: {notes ?? "No reason provided"}";
                var redirectUrl = $"/events/{eventId}/fund";
                var notificationType = isApproved
                    ? NotificationType.WithdrawalApproved
                    : NotificationType.WithdrawalRejected;

                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = eventManagerId,
                    NotificationTitle = title,
                    NotificationMessage = message,
                    NotificationType = notificationType,
                    IsRead = false,
                    RedirectUrl = redirectUrl,
                    CreatedAt = DateTime.UtcNow
                };

                // Save notification to database
                await _mongoDbContext.Notifications.InsertOneAsync(notification);

                // Send real-time notification
                await _hubContext.Clients
                    .Group($"User_{eventManagerId}")
                    .SendAsync("ReceiveNotification", notification);
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending withdrawal approval notification: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendAdminNewReportNotificationAsync(
            string reporterId,
            string reportType,
            Guid targetId,
            string reason)
        {
            try
            {
                var title = $"New {reportType} Report";
                var message = $"A new {reportType.ToLower()} report has been submitted. Reason: {reason}";

                // Create admin notification instead of regular notification
                var adminNotification = new AdminNotification
                {
                    NotificationId = Guid.NewGuid(),
                    Title = title,
                    Message = message,
                    Type = AdminNotificationType.NewReport,
                    TargetId = targetId.ToString(),
                    TargetType = AdminNotificationTargetType.Report,
                    SenderId = reporterId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _mongoDbContext.AdminNotifications.InsertOneAsync(adminNotification);

                // Send real-time notification to Admins group
                await _hubContext.Clients.Group("Admins").SendAsync("ReceiveAdminNotification", adminNotification);
                
                Console.WriteLine($"[SendAdminNewReportNotificationAsync] Sent admin notification to Admins group");

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending admin notification: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendAdminNewPostNotificationAsync(string postTitle, Guid postId, string createdByAccountId)
        {
            try
            {
                Console.WriteLine($"[SendAdminNewPostNotificationAsync] Start. PostTitle: {postTitle}, PostId: {postId}, CreatedByAccountId: {createdByAccountId}");
                
                // Kiểm tra role của người tạo
                Guid accountIdGuid;
                if (!Guid.TryParse(createdByAccountId.ToString(), out accountIdGuid))
                {
                    Console.WriteLine($"[SendAdminNewPostNotificationAsync] Invalid account id: {createdByAccountId}");
                    return ApiResponse<bool>.Fail(400, "Invalid account id");
                }
                
                var account = await _mongoDbContext.Accounts.Find(a => a.AccountId == accountIdGuid).FirstOrDefaultAsync();
                Console.WriteLine($"[SendAdminNewPostNotificationAsync] Account found: {account != null}, Role: {account?.Role}");
                
                if (account == null || account.Role == SharedPref.Enums.Role.Admin)
                {
                    // Nếu là admin thì không gửi
                    Console.WriteLine($"[SendAdminNewPostNotificationAsync] Skipping notification - Account is null or Admin role");
                    return ApiResponse<bool>.Success(true, "No notification sent for admin post");
                }

                var eventManagerUser = await ConvertAccountIdToUserIdAsync(createdByAccountId);
                var eventManagerName = eventManagerUser ?? createdByAccountId;

                var title = "New Post Pending Approval";
                var message = $"Event manager {eventManagerName} has created a new post: {postTitle}";

                Console.WriteLine($"[SendAdminNewPostNotificationAsync] Creating admin notification. Title: {title}, Message: {message}");

                var adminNotification = new AdminNotification
                {
                    NotificationId = Guid.NewGuid(),
                    Title = title,
                    Message = message,
                    Type = AdminNotificationType.NewPost,
                    TargetId = postId.ToString(),
                    TargetType = AdminNotificationTargetType.News,
                    SenderId = createdByAccountId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                Console.WriteLine($"[SendAdminNewPostNotificationAsync] AdminNotification created. NotificationId: {adminNotification.NotificationId}");
                await _mongoDbContext.AdminNotifications.InsertOneAsync(adminNotification);
                Console.WriteLine($"[SendAdminNewPostNotificationAsync] AdminNotification saved to database");

                // Send real-time notification to Admins group
                await _hubContext.Clients.Group("Admins").SendAsync("ReceiveAdminNotification", adminNotification);
                
                Console.WriteLine($"[SendAdminNewPostNotificationAsync] Sent admin notification to Admins group");

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending admin notification: {ex.Message}");
            }
        }

        // NEW: Mark notification as read
        public async Task<ApiResponse<bool>> MarkAsReadAsync(string notificationId, string userId)
        {
            try
            {
                var filter = Builders<Notification>.Filter.And(
                    Builders<Notification>.Filter.Eq(n => n.NotificationId, Guid.Parse(notificationId)),
                    Builders<Notification>.Filter.Eq(n => n.UserId, userId)
                );
                var update = Builders<Notification>.Update
                    .Set(n => n.IsRead, true)
                    .Set(n => n.ReadAt, DateTime.UtcNow);
                var result = await _mongoDbContext.Notifications.UpdateOneAsync(filter, update);
                if (result.ModifiedCount > 0)
                {
                    // Gửi realtime cập nhật trạng thái đã đọc
                    await _hubContext.Clients.Group($"User_{userId}").SendAsync("NotificationRead", notificationId);
                    return ApiResponse<bool>.Success(true);
                }
                return ApiResponse<bool>.Fail(404, "Notification not found");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error marking notification as read: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendNewsApprovedNotificationAsync(string authorId, string newsTitle, Guid newsId)
        {
            try
            {
                var user = await ConvertAccountIdToUserIdAsync(authorId);
                if (user == null)
                {
                    return ApiResponse<bool>.Fail(404, "User not found for notification");
                }
                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = user,
                    NotificationTitle = "Post Approved",
                    NotificationMessage = $"Your post '{newsTitle}' has been approved by admin.",
                    NotificationType = NotificationType.NewsApproved,
                    IsRead = false,
                    RedirectUrl = $"/news/{newsId}",
                    CreatedAt = DateTime.UtcNow
                };
                await _mongoDbContext.Notifications.InsertOneAsync(notification);
                await _hubContext.Clients.Group($"User_{user}").SendAsync("ReceiveNotification", notification);
                return ApiResponse<bool>.Success(true, "Notification sent successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification: {ex.Message}");
            }
        }

        // NEW: Mark all notifications as read for user
        public async Task<ApiResponse<bool>> MarkAllAsReadAsync(string userId)
        {
            try
            {
                var filter = Builders<Notification>.Filter.Eq(n => n.UserId, userId);
                var update = Builders<Notification>.Update
                    .Set(n => n.IsRead, true)
                    .Set(n => n.ReadAt, DateTime.UtcNow);
                var result = await _mongoDbContext.Notifications.UpdateManyAsync(filter, update);
                // Gửi realtime cập nhật trạng thái đã đọc tất cả
                await _hubContext.Clients.Group($"User_{userId}").SendAsync("AllNotificationsRead");
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error marking all notifications as read: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendNewsRejectedNotificationAsync(string authorId, string newsTitle, Guid newsId, string reason)
        {
            try
            {
                var user = await ConvertAccountIdToUserIdAsync(authorId);
                if (user == null)
                {
                    return ApiResponse<bool>.Fail(404, "User not found for notification");
                }
                var notification = new Notification
                {
                    NotificationId = Guid.NewGuid(),
                    UserId = user,
                    NotificationTitle = "Post Rejected",
                    NotificationMessage = $"Your post '{newsTitle}' has been rejected by admin. Reason: {reason}",
                    NotificationType = NotificationType.NewsRejected,
                    IsRead = false,
                    RedirectUrl = $"/news/{newsId}",
                    CreatedAt = DateTime.UtcNow
                };
                await _mongoDbContext.Notifications.InsertOneAsync(notification);
                await _hubContext.Clients.Group($"User_{user}").SendAsync("ReceiveNotification", notification);
                return ApiResponse<bool>.Success(true, "Notification sent successfully");
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification: {ex.Message}");
            }
        }

        // NEW: Delete notifications by redirect URL pattern
        public async Task<ApiResponse<bool>> DeleteNotificationsByRedirectUrlAsync(string redirectUrlPattern)
        {
            try
            {
                var filter = Builders<Notification>.Filter.Regex(n => n.RedirectUrl, new MongoDB.Bson.BsonRegularExpression(redirectUrlPattern, "i"));
                var notifications = await _mongoDbContext.Notifications.Find(filter).ToListAsync();
                var userGroups = notifications.Select(n => n.UserId).Distinct().ToList();
                var result = await _mongoDbContext.Notifications.DeleteManyAsync(filter);
                // Gửi realtime thông báo xóa cho từng user
                foreach (var userId in userGroups)
                {
                    await _hubContext.Clients.Group($"User_{userId}").SendAsync("NotificationsDeleted", redirectUrlPattern);
                }
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error deleting notifications: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendChatMessageNotificationAsync(
            IEnumerable<string> userIds,
            string chatRoomId,
            string senderId,
            string senderName,
            string messagePreview,
            string? redirectUrl = null)
        {
            try
            {
                if (userIds == null || !userIds.Any())
                {
                    return ApiResponse<bool>.Success(true, "No users to send chat message notifications to");
                }

                var regularNotifications = new List<Notification>();
                var adminNotifications = new List<AdminNotification>();
                var notificationTasks = new List<Task>();

                foreach (var userId in userIds.Distinct())
                {
                    // Không gửi cho chính sender
                    if (userId == senderId) continue;

                    // Convert userId to accountId để check role
                    var accountId = await ConvertUserIdToAccountIdAsync(userId);
                    if (string.IsNullOrEmpty(accountId)) continue;

                    // Check if account is admin
                    var isAdmin = await IsAccountAdminAsync(accountId);

                    if (isAdmin)
                    {
                        // Create AdminNotification for admin users
                        var adminNotification = new AdminNotification
                        {
                            NotificationId = Guid.NewGuid(),
                            Title = $"New message from {senderName}",
                            Message = messagePreview,
                            Type = AdminNotificationType.ChatMessage,
                            TargetId = chatRoomId,
                            TargetType = AdminNotificationTargetType.Chat,
                            SenderId = senderId,
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };
                        adminNotifications.Add(adminNotification);

                        // Send real-time notification to admin (use Admins group)
                        notificationTasks.Add(_hubContext.Clients.Group("Admins").SendAsync("ReceiveAdminNotification", adminNotification));
                    }
                    else
                    {
                        // Create regular Notification for non-admin users
                        var notification = new Notification
                        {
                            NotificationId = Guid.NewGuid(),
                            UserId = userId,
                            NotificationTitle = $"New message from {senderName}",
                            NotificationMessage = messagePreview,
                            NotificationType = NotificationType.ChatMessage,
                            IsRead = false,
                            RedirectUrl = redirectUrl ?? $"/chat/{chatRoomId}",
                            CreatedAt = DateTime.UtcNow,
                            Username = senderName
                        };
                        regularNotifications.Add(notification);

                        // Send real-time notification to user
                        notificationTasks.Add(_hubContext.Clients.Group($"User_{userId}").SendAsync("ReceiveNotification", notification));
                    }
                }

                // Save notifications to appropriate collections
                if (regularNotifications.Any())
                {
                    await _mongoDbContext.Notifications.InsertManyAsync(regularNotifications);
                    Console.WriteLine($"[SendChatMessageNotificationAsync] Saved {regularNotifications.Count} regular notifications");
                }

                if (adminNotifications.Any())
                {
                    await _mongoDbContext.AdminNotifications.InsertManyAsync(adminNotifications);
                    Console.WriteLine($"[SendChatMessageNotificationAsync] Saved {adminNotifications.Count} admin notifications");
                }

                // Send all real-time notifications
                await Task.WhenAll(notificationTasks);
                
                Console.WriteLine($"[SendChatMessageNotificationAsync] Successfully sent notifications - Regular: {regularNotifications.Count}, Admin: {adminNotifications.Count}");
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SendChatMessageNotificationAsync] Error: {ex.Message}");
                return ApiResponse<bool>.Fail(500, $"Error sending chat message notifications: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendNotificationByRolesAsync(string title, string message, List<int>? roles, bool sendEmail)
        {
            try
            {
                // Lấy danh sách account theo role
                var accountFilter = roles == null || roles.Count == 0
                    ? Builders<Data.Mongo.Entities.Account>.Filter.Empty
                    : Builders<Data.Mongo.Entities.Account>.Filter.In(a => a.Role, roles.Select(r => (SharedPref.Enums.Role)r));
                var accounts = await _mongoDbContext.Accounts.Find(accountFilter).ToListAsync();
                if (accounts == null || accounts.Count == 0)
                {
                    return ApiResponse<bool>.Success(true, "No users found for the selected roles");
                }
                var accountIdToRole = accounts.ToDictionary(a => a.AccountId.ToString(), a => ((int)a.Role).ToString());
                var accountIds = accounts.Select(a => a.AccountId.ToString()).ToList();
                // Lấy user theo accountId
                var users = await _mongoDbContext.Users.Find(u => accountIds.Contains(u.AccountId)).ToListAsync();
                var userIdToEmail = users.ToDictionary(u => u.UserId.ToString(), u => u.Email);
                var userIdToAccountId = users.ToDictionary(u => u.UserId.ToString(), u => u.AccountId);
                // Lấy user config để kiểm tra ReceiveEmail
                var userIds = users.Select(u => u.UserId.ToString()).ToList();
                var userConfigs = await _mongoDbContext.UserConfigs.Find(uc => userIds.Contains(uc.UserId)).ToListAsync();
                var userIdToReceiveEmail = userConfigs.ToDictionary(uc => uc.UserId, uc => uc.ReceiveEmail);
                // Gửi notification hệ thống
                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();
                foreach (var user in users)
                {
                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = user.UserId.ToString(),
                        NotificationTitle = title,
                        NotificationMessage = message,
                        NotificationType = NotificationType.Other,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };
                    notifications.Add(notification);
                    notificationTasks.Add(_hubContext.Clients.Group($"User_{user.UserId}").SendAsync("ReceiveNotification", notification));
                }
                if (notifications.Any())
                {
                    await _mongoDbContext.Notifications.InsertManyAsync(notifications);
                }
                await Task.WhenAll(notificationTasks);
                // Gửi email nếu cần
                if (sendEmail)
                {
                    var emailTasks = new List<Task>();
                    foreach (var user in users)
                    {
                        if (userIdToReceiveEmail.TryGetValue(user.UserId.ToString(), out var receiveEmail) && receiveEmail)
                        {
                            var email = user.Email;
                            if (!string.IsNullOrEmpty(email))
                            {
                                var subject = title;
                                var body = message;
                                emailTasks.Add(_notificationEmailService.SendNotificationEmailAsync(email, subject, body));
                            }
                        }
                    }
                    await Task.WhenAll(emailTasks);
                }
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification by roles: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendNotificationByEventAttendanceAsync(string eventId, string title, string message, List<int>? roles, bool sendEmail)
        {
            try
            {
                // Lấy danh sách attendance theo eventId và roles
                var attendanceFilter = Builders<Data.Mongo.Entities.Attendance>.Filter.Eq(a => a.EventId, eventId);
                if (roles != null && roles.Count > 0)
                {
                    attendanceFilter &= Builders<Data.Mongo.Entities.Attendance>.Filter.In(a => a.Role, roles.Select(r => (SharedPref.Enums.Role)r));
                }
                var attendances = await _mongoDbContext.Attendances.Find(attendanceFilter).ToListAsync();
                if (attendances == null || attendances.Count == 0)
                {
                    return ApiResponse<bool>.Success(true, "No users found for the selected roles in this event");
                }
                var accountIds = attendances.Select(a => a.AccountId).ToList();
                // Lấy user theo accountId
                var users = await _mongoDbContext.Users.Find(u => accountIds.Contains(u.AccountId)).ToListAsync();
                var userIds = users.Select(u => u.UserId.ToString()).ToList();
                var userIdToEmail = users.ToDictionary(u => u.UserId.ToString(), u => u.Email);
                // Lấy user config để kiểm tra ReceiveEmail
                var userConfigs = await _mongoDbContext.UserConfigs.Find(uc => userIds.Contains(uc.UserId)).ToListAsync();
                var userIdToReceiveEmail = userConfigs.ToDictionary(uc => uc.UserId, uc => uc.ReceiveEmail);
                // Gửi notification hệ thống
                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();
                foreach (var user in users)
                {
                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = user.UserId.ToString(),
                        NotificationTitle = title,
                        NotificationMessage = message,
                        NotificationType = NotificationType.Other,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };
                    notifications.Add(notification);
                    notificationTasks.Add(_hubContext.Clients.Group($"User_{user.UserId}").SendAsync("ReceiveNotification", notification));
                }
                if (notifications.Any())
                {
                    await _mongoDbContext.Notifications.InsertManyAsync(notifications);
                }
                await Task.WhenAll(notificationTasks);
                // Gửi email nếu cần
                if (sendEmail)
                {
                    var emailTasks = new List<Task>();
                    foreach (var user in users)
                    {
                        if (userIdToReceiveEmail.TryGetValue(user.UserId.ToString(), out var receiveEmail) && receiveEmail)
                        {
                            var email = user.Email;
                            if (!string.IsNullOrEmpty(email))
                            {
                                var subject = title;
                                var body = message;
                                emailTasks.Add(_notificationEmailService.SendNotificationEmailAsync(email, subject, body));
                            }
                        }
                    }
                    await Task.WhenAll(emailTasks);
                }
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification by event attendance: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendNotificationByEventWishlistAsync(string eventId, string title, string message, bool sendEmail)
        {
            try
            {
                // Chuyển eventId sang Guid
                if (!Guid.TryParse(eventId, out var eventGuid))
                {
                    return ApiResponse<bool>.Fail(400, "Invalid eventId format");
                }
                // Lấy danh sách wishlist theo eventId
                var wishlists = await _mongoDbContext.WishLists.Find(w => w.EventId == eventGuid).ToListAsync();
                if (wishlists == null || wishlists.Count == 0)
                {
                    return ApiResponse<bool>.Success(true, "No users found following this event");
                }
                var userGuids = wishlists.Select(w => w.UserId).ToList();
                // Lấy user theo userId
                var users = await _mongoDbContext.Users.Find(u => userGuids.Contains(u.UserId)).ToListAsync();
                var userIds = users.Select(u => u.UserId.ToString()).ToList();
                var userIdToEmail = users.ToDictionary(u => u.UserId.ToString(), u => u.Email);
                // Lấy user config để kiểm tra ReceiveEmail
                var userConfigs = await _mongoDbContext.UserConfigs.Find(uc => userIds.Contains(uc.UserId)).ToListAsync();
                var userIdToReceiveEmail = userConfigs.ToDictionary(uc => uc.UserId, uc => uc.ReceiveEmail);
                // Gửi notification hệ thống
                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();
                foreach (var user in users)
                {
                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = user.UserId.ToString(),
                        NotificationTitle = title,
                        NotificationMessage = message,
                        NotificationType = NotificationType.Other,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };
                    notifications.Add(notification);
                    notificationTasks.Add(_hubContext.Clients.Group($"User_{user.UserId}").SendAsync("ReceiveNotification", notification));
                }
                if (notifications.Any())
                {
                    await _mongoDbContext.Notifications.InsertManyAsync(notifications);
                }
                await Task.WhenAll(notificationTasks);
                // Gửi email nếu cần
                if (sendEmail)
                {
                    var emailTasks = new List<Task>();
                    foreach (var user in users)
                    {
                        if (userIdToReceiveEmail.TryGetValue(user.UserId.ToString(), out var receiveEmail) && receiveEmail)
                        {
                            var email = user.Email;
                            if (!string.IsNullOrEmpty(email))
                            {
                                var subject = title;
                                var body = message;
                                emailTasks.Add(_notificationEmailService.SendNotificationEmailAsync(email, subject, body));
                            }
                        }
                    }
                    await Task.WhenAll(emailTasks);
                }
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification by event wishlist: {ex.Message}");
            }
        }

        public async Task<ApiResponse<bool>> SendNotificationByEventFollowersAsync(string eventManagerId, string title, string message, bool sendEmail)
        {
            try
            {
                // Chuyển eventManagerId sang Guid
                if (!Guid.TryParse(eventManagerId, out var eventManagerGuid))
                {
                    return ApiResponse<bool>.Fail(400, "Invalid eventManagerId format");
                }
                // Lấy danh sách follow theo followingId = eventManagerId
                var follows = await _mongoDbContext.Follows.Find(f => f.FollowingId == eventManagerGuid && f.IsActive).ToListAsync();
                if (follows == null || follows.Count == 0)
                {
                    return ApiResponse<bool>.Success(true, "No users found following this event manager");
                }
                var followerGuids = follows.Select(f => f.FollowerId).ToList();
                // Lấy user theo userId
                var users = await _mongoDbContext.Users.Find(u => followerGuids.Contains(u.UserId)).ToListAsync();
                var userIds = users.Select(u => u.UserId.ToString()).ToList();
                var userIdToEmail = users.ToDictionary(u => u.UserId.ToString(), u => u.Email);
                // Lấy user config để kiểm tra ReceiveEmail
                var userConfigs = await _mongoDbContext.UserConfigs.Find(uc => userIds.Contains(uc.UserId)).ToListAsync();
                var userIdToReceiveEmail = userConfigs.ToDictionary(uc => uc.UserId, uc => uc.ReceiveEmail);
                // Gửi notification hệ thống
                var notifications = new List<Notification>();
                var notificationTasks = new List<Task>();
                foreach (var user in users)
                {
                    var notification = new Notification
                    {
                        NotificationId = Guid.NewGuid(),
                        UserId = user.UserId.ToString(),
                        NotificationTitle = title,
                        NotificationMessage = message,
                        NotificationType = NotificationType.Other,
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    };
                    notifications.Add(notification);
                    notificationTasks.Add(_hubContext.Clients.Group($"User_{user.UserId}").SendAsync("ReceiveNotification", notification));
                }
                if (notifications.Any())
                {
                    await _mongoDbContext.Notifications.InsertManyAsync(notifications);
                }
                await Task.WhenAll(notificationTasks);
                // Gửi email nếu cần
                if (sendEmail)
                {
                    var emailTasks = new List<Task>();
                    foreach (var user in users)
                    {
                        if (userIdToReceiveEmail.TryGetValue(user.UserId.ToString(), out var receiveEmail) && receiveEmail)
                        {
                            var email = user.Email;
                            if (!string.IsNullOrEmpty(email))
                            {
                                var subject = title;
                                var body = message;
                                emailTasks.Add(_notificationEmailService.SendNotificationEmailAsync(email, subject, body));
                            }
                        }
                    }
                    await Task.WhenAll(emailTasks);
                }
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, $"Error sending notification by event followers: {ex.Message}");
            }
        }

        public async Task<List<string>> GetUserIdsByRolesAsync(List<int>? roles)
        {
            var accountFilter = roles == null || roles.Count == 0
                ? Builders<Data.Mongo.Entities.Account>.Filter.Empty
                : Builders<Data.Mongo.Entities.Account>.Filter.In(a => a.Role, roles.Select(r => (SharedPref.Enums.Role)r));
            var accounts = await _mongoDbContext.Accounts.Find(accountFilter).ToListAsync();
            if (accounts == null || accounts.Count == 0) return new List<string>();
            var accountIds = accounts.Select(a => a.AccountId.ToString()).ToList();
            var users = await _mongoDbContext.Users.Find(u => accountIds.Contains(u.AccountId)).ToListAsync();
            return users.Select(u => u.UserId.ToString()).ToList();
        }

        public async Task<List<string>> GetUserIdsByEventAttendanceAsync(string eventId, List<int>? roles)
        {
            var attendanceFilter = Builders<Data.Mongo.Entities.Attendance>.Filter.Eq(a => a.EventId, eventId);
            if (roles != null && roles.Count > 0)
            {
                attendanceFilter &= Builders<Data.Mongo.Entities.Attendance>.Filter.In(a => a.Role, roles.Select(r => (SharedPref.Enums.Role)r));
            }
            var attendances = await _mongoDbContext.Attendances.Find(attendanceFilter).ToListAsync();
            if (attendances == null || attendances.Count == 0) return new List<string>();
            var accountIds = attendances.Select(a => a.AccountId).ToList();
            var users = await _mongoDbContext.Users.Find(u => accountIds.Contains(u.AccountId)).ToListAsync();
            return users.Select(u => u.UserId.ToString()).ToList();
        }

        public async Task<List<string>> GetUserIdsByEventWishlistAsync(string eventId)
        {
            if (!Guid.TryParse(eventId, out var eventGuid)) return new List<string>();
            var wishlists = await _mongoDbContext.WishLists.Find(w => w.EventId == eventGuid).ToListAsync();
            if (wishlists == null || wishlists.Count == 0) return new List<string>();
            var userGuids = wishlists.Select(w => w.UserId).ToList();
            var users = await _mongoDbContext.Users.Find(u => userGuids.Contains(u.UserId)).ToListAsync();
            return users.Select(u => u.UserId.ToString()).ToList();
        }

        public async Task<List<string>> GetUserIdsByEventFollowersAsync(string eventManagerId)
        {
            if (!Guid.TryParse(eventManagerId, out var eventManagerGuid)) return new List<string>();
            var follows = await _mongoDbContext.Follows.Find(f => f.FollowingId == eventManagerGuid && f.IsActive).ToListAsync();
            if (follows == null || follows.Count == 0) return new List<string>();
            var followerGuids = follows.Select(f => f.FollowerId).ToList();
            var users = await _mongoDbContext.Users.Find(u => followerGuids.Contains(u.UserId)).ToListAsync();
            return users.Select(u => u.UserId.ToString()).ToList();
        }

        // Helper: Lấy senderId và senderName từ HttpContext.User (AccountId), join sang User
        private (string? senderId, string? senderName) GetSenderInfo(HttpContext httpContext)
        {
            var accountId = httpContext.User?.Claims?.FirstOrDefault(c => c.Type == "accountid")?.Value;
            if (string.IsNullOrEmpty(accountId)) return (null, null);
            var user = _mongoDbContext.Users.Find(u => u.AccountId == accountId).FirstOrDefault();
            if (user == null) return (null, null);
            return (user.UserId.ToString(), user.FullName);
        }

        public async Task<(string UserId, string FullName)?> GetUserByAccountId(string accountId)
        {
            var user = await _mongoDbContext.Users.Find(u => u.AccountId == accountId).FirstOrDefaultAsync();
            if (user == null) return null;
            return (user.UserId.ToString(), user.FullName);
        }
    }
} 