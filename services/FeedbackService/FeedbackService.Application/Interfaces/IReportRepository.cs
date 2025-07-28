using Data.Mongo.Entities;

namespace FeedbackService.Application.Interfaces
{
    public interface IReportRepository
    {
        Task<Report> CreateReportAsync(Report report);
        Task<Report?> GetReportByIdAsync(Guid reportId);
        Task<List<Report>> GetReportsByTargetIdAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType);
        Task<List<Report>> GetReportsByReporterIdAsync(string reporterId);
        Task<List<Report>> GetAllReportsAsync();
        Task<List<Report>> GetReportsByStatusAsync(Data.Mongo.Entities.ReportStatus status);
        Task<Report> UpdateReportStatusAsync(Guid reportId, Data.Mongo.Entities.ReportStatus status);
        Task<Report> UpdateReportStatusAndNoteAsync(Guid reportId, Data.Mongo.Entities.ReportStatus status, string note);
        Task<bool> DeleteReportAsync(Guid reportId);
        
        // Helper methods
        Task<User?> GetUserByAccountId(string accountId);
        
        // New methods for getting target and reporter names
        Task<string?> GetTargetNameAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType);
        Task<string?> GetReporterNameAsync(string reporterId);
    }
} 