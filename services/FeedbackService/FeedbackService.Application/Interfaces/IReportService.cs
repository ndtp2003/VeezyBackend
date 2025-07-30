using FeedbackService.Application.DTOs.Requests;
using FeedbackService.Application.DTOs.Responses;
using FeedbackService.Application.Common;
using Data.Mongo.Entities;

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
        Task<ApiResponse<List<ReportResponseDto>>> GetReportsByTargetIdAsync(string targetId, SharedPref.Enums.ReportTargetType targetType);
        Task<ApiResponse<ReportResponseDto>> GetReportByIdAsync(Guid reportId);
        Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetAllReportsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetPendingReportsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetResolvedReportsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetRejectedReportsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetReportsWithFilterAsync(ReportFilterDto filter);
        Task<ApiResponse<ReportResponseDto>> ResolveReportAsync(Guid reportId, string note);
        Task<ApiResponse<ReportResponseDto>> RejectReportAsync(Guid reportId, string note);
        Task<ApiResponse<bool>> DeleteReportAsync(Guid reportId, string userId, bool isAdmin);
        Task<ApiResponse<PaginatedResponseDto<ReportResponseDto>>> GetReportsByReporterIdAsync(string reporterId, PaginationRequestDto pagination);
        
        // Helper methods
        Task<User?> GetUserByAccountId(string accountId);
    }
} 