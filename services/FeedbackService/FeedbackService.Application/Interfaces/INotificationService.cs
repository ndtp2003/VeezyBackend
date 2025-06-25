using FeedbackService.Application.Common;

namespace FeedbackService.Application.Interfaces
{
    public interface INotificationService
    {
        Task<ApiResponse<bool>> SendAdminNewReportNotificationAsync(
            string reporterId,
            string reportType,
            Guid targetId,
            string reason);
    }
} 