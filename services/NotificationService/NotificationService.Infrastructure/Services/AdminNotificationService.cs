using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using NotificationService.Application.Common;
using NotificationService.Application.DTOs.Responses;
using NotificationService.Application.Interfaces;
using Microsoft.Extensions.Logging;
using SharedPref.Enums;
using Microsoft.AspNetCore.SignalR;
using SharedPref.Hubs;

namespace NotificationService.Infrastructure.Services
{
    public class AdminNotificationService : IAdminNotificationService
    {
        private readonly MongoDbContext _mongoContext;
        private readonly ILogger<AdminNotificationService> _logger;
        private readonly IHubContext<NotificationHub> _hubContext;

        public AdminNotificationService(MongoDbContext mongoContext, ILogger<AdminNotificationService> logger, IHubContext<NotificationHub> hubContext)
        {
            _mongoContext = mongoContext;
            _logger = logger;
            _hubContext = hubContext;
        }

        public async Task<ApiResponse<bool>> CreateAdminNotificationAsync(
            string title,
            string message,
            AdminNotificationType type,
            string? targetId = null,
            string? targetType = null,
            string? senderId = null)
        {
            try
            {
                var notification = new AdminNotification
                {
                    NotificationId = Guid.NewGuid(),
                    Title = title,
                    Message = message,
                    Type = type,
                    TargetId = targetId,
                    TargetType = AdminNotificationTargetType.Event, // Changed from targetType (string)
                    SenderId = senderId,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _mongoContext.AdminNotifications.InsertOneAsync(notification);
                _logger.LogInformation("Created admin notification: {NotificationId}, Type: {Type}", 
                    notification.NotificationId, type);
                    
                Console.WriteLine($"[AdminNotificationService] Sending ReceiveAdminNotification to Admins group");
                Console.WriteLine($"[AdminNotificationService] Notification data: Id={notification.NotificationId}, Title={notification.Title}, Type={notification.Type}");
                    
                // Gửi realtime cho tất cả admin
                await _hubContext.Clients.Group("Admins").SendAsync("ReceiveAdminNotification", notification);
                
                Console.WriteLine($"[AdminNotificationService] Successfully sent ReceiveAdminNotification event");
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating admin notification");
                return ApiResponse<bool>.Fail(500, "Failed to create admin notification");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<AdminNotificationResponseDto>>> GetAdminNotificationsAsync(
            int page = 1,
            int pageSize = 10,
            bool? isRead = null)
        {
            try
            {
                var filter = Builders<AdminNotification>.Filter.Empty;
                if (isRead.HasValue)
                {
                    filter = Builders<AdminNotification>.Filter.Eq(n => n.IsRead, isRead.Value);
                }
                var totalCount = await _mongoContext.AdminNotifications.CountDocumentsAsync(filter);
                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
                var skip = (page - 1) * pageSize;
                var notifications = await _mongoContext.AdminNotifications
                    .Find(filter)
                    .SortByDescending(n => n.CreatedAt)
                    .Skip(skip)
                    .Limit(pageSize)
                    .ToListAsync();
                var response = notifications.Select(MapToResponseDto).ToList();
                var paginated = new NotificationService.Application.Common.PaginatedResponseDto<AdminNotificationResponseDto>
                {
                    Items = response,
                    TotalItems = (int)totalCount,
                    TotalPages = totalPages,
                    CurrentPage = page,
                    HasNextPage = page < totalPages,
                    HasPreviousPage = page > 1
                };
                return ApiResponse<PaginatedResponseDto<AdminNotificationResponseDto>>.Success(paginated);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting admin notifications");
                return ApiResponse<PaginatedResponseDto<AdminNotificationResponseDto>>.Fail(500, "Failed to get admin notifications");
            }
        }

        public async Task<ApiResponse<bool>> MarkAsReadAsync(Guid notificationId)
        {
            try
            {
                var update = Builders<AdminNotification>.Update
                    .Set(n => n.IsRead, true)
                    .Set(n => n.ReadAt, DateTime.UtcNow)
                    .Set(n => n.UpdatedAt, DateTime.UtcNow);

                var result = await _mongoContext.AdminNotifications
                    .UpdateOneAsync(n => n.NotificationId == notificationId, update);

                if (result.ModifiedCount > 0)
                {
                    _logger.LogInformation("Marked admin notification as read: {NotificationId}", notificationId);
                    // Gửi realtime cập nhật trạng thái đã đọc
                    await _hubContext.Clients.Group("Admins").SendAsync("AdminNotificationRead", notificationId);
                    return ApiResponse<bool>.Success(true);
                }

                return ApiResponse<bool>.Fail(404, "Notification not found");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking admin notification as read");
                return ApiResponse<bool>.Fail(500, "Failed to mark notification as read");
            }
        }

        public async Task<ApiResponse<bool>> MarkAllAsReadAsync()
        {
            try
            {
                var update = Builders<AdminNotification>.Update
                    .Set(n => n.IsRead, true)
                    .Set(n => n.ReadAt, DateTime.UtcNow)
                    .Set(n => n.UpdatedAt, DateTime.UtcNow);

                var result = await _mongoContext.AdminNotifications
                    .UpdateManyAsync(n => !n.IsRead, update);

                _logger.LogInformation("Marked {Count} admin notifications as read", result.ModifiedCount);
                // Gửi realtime cập nhật trạng thái đã đọc tất cả
                await _hubContext.Clients.Group("Admins").SendAsync("AdminAllNotificationsRead");
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking all admin notifications as read");
                return ApiResponse<bool>.Fail(500, "Failed to mark all notifications as read");
            }
        }

        public async Task<ApiResponse<int>> GetUnreadCountAsync()
        {
            try
            {
                var count = await _mongoContext.AdminNotifications
                    .CountDocumentsAsync(n => !n.IsRead);

                return ApiResponse<int>.Success((int)count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting unread admin notification count");
                return ApiResponse<int>.Fail(500, "Failed to get unread count");
            }
        }

        public async Task<ApiResponse<bool>> DeleteNotificationAsync(Guid notificationId)
        {
            try
            {
                var result = await _mongoContext.AdminNotifications
                    .DeleteOneAsync(n => n.NotificationId == notificationId);

                if (result.DeletedCount > 0)
                {
                    _logger.LogInformation("Deleted admin notification: {NotificationId}", notificationId);
                    // Gửi realtime thông báo xóa
                    await _hubContext.Clients.Group("Admins").SendAsync("AdminNotificationDeleted", notificationId);
                    return ApiResponse<bool>.Success(true);
                }

                return ApiResponse<bool>.Fail(404, "Notification not found");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting admin notification");
                return ApiResponse<bool>.Fail(500, "Failed to delete notification");
            }
        }

        private AdminNotificationResponseDto MapToResponseDto(AdminNotification notification)
        {
            return new AdminNotificationResponseDto
            {
                NotificationId = notification.NotificationId,
                Title = notification.Title,
                Message = notification.Message,
                Type = notification.Type,
                TargetId = notification.TargetId,
                TargetType = notification.TargetType, // Đã là enum
                SenderId = notification.SenderId,
                IsRead = notification.IsRead,
                ReadAt = notification.ReadAt,
                CreatedAt = notification.CreatedAt,
                UpdatedAt = notification.UpdatedAt
            };
        }
    }
} 