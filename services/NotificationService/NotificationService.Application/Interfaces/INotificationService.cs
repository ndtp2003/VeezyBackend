using NotificationService.Application.Common;
using NotificationService.Application.DTOs.Responses;

namespace NotificationService.Application.Interfaces
{
    public interface INotificationService
    {
        Task<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>> GetUserNotificationsAsync(string userId, int page, int pageSize);
        Task<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>> GetAllNotificationsAsync(int page, int pageSize);
    }
} 