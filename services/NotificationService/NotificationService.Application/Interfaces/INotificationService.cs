using NotificationService.Application.Common;
using NotificationService.Application.DTOs.Responses;
using SharedPref.Enums;

namespace NotificationService.Application.Interfaces
{
    public interface INotificationService
    {
        Task<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>> GetUserNotificationsAsync(
            string userId,
            int page = 1,
            int pageSize = 10);

        // NEW: Mark notification as read
        Task<ApiResponse<bool>> MarkAsReadAsync(string notificationId, string userId);
        
        // NEW: Mark all notifications as read for user
        Task<ApiResponse<bool>> MarkAllAsReadAsync(string userId);

        Task<ApiResponse<PaginatedResponseDto<NotificationResponseDto>>> GetAllNotificationsAsync(int page, int pageSize);
        
        // New methods for event manager notifications
        Task<ApiResponse<bool>> SendEventManagerNotificationAsync(
            Guid eventManagerId,
            string title,
            string message,
            NotificationType notificationType,
            string? redirectUrl = null);
            
        Task<ApiResponse<bool>> SendEventManagerNewEventNotificationAsync(
            Guid eventManagerId,
            string eventName,
            Guid eventId);
            
        Task<ApiResponse<bool>> SendEventManagerUpdateEventNotificationAsync(
            Guid eventManagerId,
            string eventName,
            Guid eventId);
            
        Task<ApiResponse<bool>> SendEventManagerNewPostNotificationAsync(
            Guid eventManagerId,
            string postTitle,
            Guid postId);

        // New method for sending notifications to admin
        Task<ApiResponse<bool>> SendAdminNewEventNotificationAsync(
            string eventName,
            Guid eventId,
            string createdBy);

        // New method for sending notifications to multiple users
        Task<ApiResponse<bool>> SendNotificationToUsersAsync(
            IEnumerable<string> userIds,
            string title,
            string message,
            NotificationType notificationType,
            string? redirectUrl = null);

        Task<ApiResponse<bool>> SendAssignedNotificationAsync(
            string userIds,
            string title,
            string message,
            NotificationType notificationType,
            string? redirectUrl = null);

        // New methods for batch notification processing
        Task<ApiResponse<List<string>>> QueueNotificationBatchAsync(
            IEnumerable<string> userIds,
            string title,
            string message,
            NotificationType notificationType,
            string? senderId = null,
            string? senderName = null,
            int batchSize = 200,
            bool sendEmail = false
        );

        Task<ApiResponse<string>> QueueCustomNotificationBatchAsync(
            IEnumerable<(string userId, string title, string message)> userNotifications,
            NotificationType notificationType,
            string? redirectUrl = null,
            int batchSize = 100);

        Task<ApiResponse<bool>> ProcessNotificationBatchAsync(string batchId);

        // New methods for event approval/rejection notifications
        Task<ApiResponse<bool>> SendEventApprovalNotificationAsync(
            string eventManagerId,
            string eventName,
            Guid eventId,
            bool isApproved,
            string? rejectionReason = null);

        // New methods for withdrawal notifications
        Task<ApiResponse<bool>> SendWithdrawalRequestNotificationAsync(
            string eventManagerId,
            string eventName,
            Guid eventId,
            decimal amount);

        Task<ApiResponse<bool>> SendWithdrawalApprovalNotificationAsync(
            string eventManagerId,
            string eventName,
            Guid eventId,
            decimal amount,
            bool isApproved,
            string? notes = null);
        // New method for sending notifications to admin about new reports
        Task<ApiResponse<bool>> SendAdminNewReportNotificationAsync(
            string reporterId,
            string reportType,
            Guid targetId,
            string reason);

        // Send notification to a single user
        Task<ApiResponse<bool>> SendNotificationToUserAsync(
            string accountId,
            string title,
            string message,
            NotificationType notificationType,
            string? redirectUrl = null);
        Task<ApiResponse<bool>> SendNewsApprovedNotificationAsync(
            string authorId,
            string newsTitle,
            Guid newsId);

        Task<ApiResponse<bool>> SendNewsRejectedNotificationAsync(
            string authorId,
            string newsTitle,
            Guid newsId,
            string reason);

        // NEW: Delete notifications by redirect URL pattern
        Task<ApiResponse<bool>> DeleteNotificationsByRedirectUrlAsync(string redirectUrlPattern);
        Task<ApiResponse<bool>> SendAdminNewPostNotificationAsync(string postTitle, Guid postId, string createdByAccountId);
        // NEW: Send notification when new chat message is sent
        Task<ApiResponse<bool>> SendChatMessageNotificationAsync(
            IEnumerable<string> userIds,
            string chatRoomId,
            string senderId,
            string senderName,
            string messagePreview,
            string? redirectUrl = null);
        Task<ApiResponse<bool>> SendNotificationByRolesAsync(string title, string message, List<int>? roles, bool sendEmail);
        Task<ApiResponse<bool>> SendNotificationByEventAttendanceAsync(string eventId, string title, string message, List<int>? roles, bool sendEmail);
        Task<ApiResponse<bool>> SendNotificationByEventWishlistAsync(string eventId, string title, string message, bool sendEmail);
        Task<ApiResponse<bool>> SendNotificationByEventFollowersAsync(string eventManagerId, string title, string message, bool sendEmail);
        Task<List<string>> GetUserIdsByRolesAsync(List<int>? roles);
        Task<List<string>> GetUserIdsByEventAttendanceAsync(string eventId, List<int>? roles);
        Task<List<string>> GetUserIdsByEventWishlistAsync(string eventId);
        Task<List<string>> GetUserIdsByEventFollowersAsync(string eventManagerId);
        Task<(string UserId, string FullName)?> GetUserByAccountId(string accountId);
    }
} 