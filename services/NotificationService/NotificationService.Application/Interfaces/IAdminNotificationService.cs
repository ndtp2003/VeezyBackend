using NotificationService.Application.DTOs.Responses;
using NotificationService.Application.Common;
using Data.Mongo.Entities;
using SharedPref.Enums;

namespace NotificationService.Application.Interfaces
{
    public interface IAdminNotificationService
    {
        Task<ApiResponse<bool>> CreateAdminNotificationAsync(
            string title,
            string message,
            AdminNotificationType type,
            string? targetId = null,
            string? targetType = null,
            string? senderId = null
        );

        Task<ApiResponse<PaginatedResponseDto<AdminNotificationResponseDto>>> GetAdminNotificationsAsync(
            int page = 1,
            int pageSize = 10,
            bool? isRead = null
        );

        Task<ApiResponse<bool>> MarkAsReadAsync(Guid notificationId);
        Task<ApiResponse<bool>> MarkAllAsReadAsync();
        Task<ApiResponse<int>> GetUnreadCountAsync();
        Task<ApiResponse<bool>> DeleteNotificationAsync(Guid notificationId);
    }
} 