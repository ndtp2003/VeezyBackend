using FeedbackService.Application.DTOs.Requests;
using FeedbackService.Application.DTOs.Responses;
using FeedbackService.Application.Common;

namespace FeedbackService.Application.Interfaces
{
    public interface IReportService
    {
        // Report methods
        Task<ApiResponse<ReportResponseDto>> ReportEventAsync(Guid eventId, ReportDto reportDto, string reporterId);
        Task<ApiResponse<ReportResponseDto>> ReportEventManagerAsync(string eventManagerId, ReportDto reportDto, string reporterId);
        Task<ApiResponse<ReportResponseDto>> ReportCommentAsync(Guid commentId, ReportDto reportDto, string reporterId);
        Task<ApiResponse<ReportResponseDto>> ReportNewsAsync(Guid newsId, ReportDto reportDto, string reporterId);
        
        // Get reports methods
        Task<ApiResponse<List<ReportResponseDto>>> GetReportsByTargetIdAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType);
        Task<ApiResponse<List<ReportResponseDto>>> GetReportsByReporterIdAsync(string reporterId);
        Task<ApiResponse<List<ReportResponseDto>>> GetAllReportsAsync();
        Task<ApiResponse<ReportResponseDto>> UpdateReportStatusAsync(Guid reportId, Data.Mongo.Entities.ReportStatus status);
    }
} 