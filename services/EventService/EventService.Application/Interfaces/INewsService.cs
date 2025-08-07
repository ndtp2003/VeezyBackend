using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using Data.Mongo.Entities;

namespace EventService.Application.Interfaces
{
    public interface INewsService
    {
        Task<ApiResponse<NewsResponseDto>> CreateNewsAsync(CreateNewsDto news);
        Task<ApiResponse<NewsResponseDto>> GetNewsByIdAsync(Guid newsId);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetNewsByAuthorAsync(PaginationRequestDto pagination, string authorId);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetNewsByAuthorPublicAsync(PaginationRequestDto pagination, string authorId);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetNewsByEventAsync(PaginationRequestDto pagination, string eventId);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetAllNewsAsync(PaginationRequestDto pagination, NewsFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetPendingNewsAsync(PaginationRequestDto pagination, NewsFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetRejectedNewsAsync(PaginationRequestDto pagination, NewsFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetMyNewsAsync(PaginationRequestDto pagination, string authorId, NewsFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseHomeDto>>> GetAllNewsHomeAsync(PaginationRequestDto pagination, NewsFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetAllNewsActiveAsync(PaginationRequestDto pagination, NewsFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetAllApprovedNewsAsync(PaginationRequestDto pagination, NewsFilterDto? filter = null);
        Task<ApiResponse<NewsResponseDto>> UpdateNewsAsync(Guid newsId, UpdateNewsDto updateNewsDto);
        Task<ApiResponse<bool>> DeleteNewsAsync(Guid newsId);
        Task<ApiResponse<NewsReportResponseDto>> ReportNewsAsync(Guid newsId, ReportNewsDto reportDto, string reporterId);
        Task<ApiResponse<List<NewsReportResponseDto>>> GetNewsReportsByNewsIdAsync(string newsId);
        Task<ApiResponse<List<NewsReportResponseDto>>> GetNewsReportsByReporterIdAsync(string reporterId);
        Task<ApiResponse<List<NewsReportResponseDto>>> GetAllNewsReportsAsync();
        Task<ApiResponse<NewsReportResponseDto>> UpdateNewsReportStatusAsync(Guid reportId, ReportStatus status);
        Task<ApiResponse<PaginatedResponseDto<NewsResponseDto>>> GetNewsFromFollowedEventManagersAsync(PaginationRequestDto pagination, string userId);
        Task<ApiResponse<NewsResponseDto>> ApproveNewsAsync(Guid newsId);
        Task<ApiResponse<NewsResponseDto>> RejectNewsAsync(Guid newsId, string rejectionReason);
        Task<User?> GetUserByAccountId(string accountId);
        Task<ApiResponse<bool>> MigrateNewsStatusToIsApproveAsync();
        Task<ApiResponse<NewsResponseDto>> UpdateNewsStatusAsync(Guid newsId, bool status);
        Task DeleteReportsByTargetIdAndTypeAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType);
        Task<long> DeleteNewsByEventIdAsync(string eventId);
    }
} 