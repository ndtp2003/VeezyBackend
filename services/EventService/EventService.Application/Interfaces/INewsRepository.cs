using Data.Mongo.Entities;
using EventService.Domain.Models;
using EventService.Application.DTOs.Requests;

namespace EventService.Application.Interfaces
{
    public interface INewsRepository
    {
        Task<News> CreateNewsAsync(News news);
        Task<News?> GetNewsByIdAsync(Guid newsId);
        Task<List<News>> GetNewsByEventAsync(string eventId);
        Task<List<News>> GetNewsByAuthorAsync(string authorId);
        Task<List<News>> GetNewsByAuthorPublicAsync(string authorId);
        Task<List<News>> GetAllNewsAsync(NewsFilterDto? filter = null);
        Task<List<News>> GetNewsByIsApproveAsync(NewsStatus isApprove, NewsFilterDto? filter = null);
        Task<List<News>> GetAllNewsHomeAsync(NewsFilterDto? filter = null);
        Task<List<News>> GetAllNewsActiveAsync(NewsFilterDto? filter = null);
        Task<List<News>> GetAllApprovedNewsAsync(NewsFilterDto? filter = null);
        Task<News> UpdateNewsAsync(News news);
        Task<bool> DeleteNewsAsync(Guid newsId);
        Task<long> DeleteNewsByEventIdAsync(string eventId);
        Task DeleteReportsByTargetIdAndTypeAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType);

        // Report methods
        Task<Report> CreateNewsReportAsync(Report report);
        Task<Report?> GetNewsReportByIdAsync(Guid reportId);
        Task<List<Report>> GetNewsReportsByNewsIdAsync(string newsId);
        Task<List<Report>> GetNewsReportsByReporterIdAsync(string reporterId);
        Task<List<Report>> GetAllNewsReportsAsync();
        Task<Report> UpdateNewsReportStatusAsync(Guid reportId, ReportStatus status);

        // New method for getting news from followed event managers
        Task<List<News>> GetNewsFromFollowedEventManagersAsync(string userId);
    }
} 