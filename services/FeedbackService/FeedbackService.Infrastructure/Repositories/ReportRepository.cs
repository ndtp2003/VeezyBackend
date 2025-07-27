using MongoDB.Driver;
using Data.Mongo.Entities;
using FeedbackService.Application.Interfaces;

namespace FeedbackService.Infrastructure.Repositories
{
    public class ReportRepository : IReportRepository
    {
        private readonly IMongoCollection<Report> _reports;
        private readonly IMongoCollection<User> _users;

        public ReportRepository(IMongoDatabase database)
        {
            _reports = database.GetCollection<Report>("Reports");
            _users = database.GetCollection<User>("Users");
        }

        public async Task<Report> CreateReportAsync(Report report)
        {
            await _reports.InsertOneAsync(report);
            return report;
        }

        public async Task<Report?> GetReportByIdAsync(Guid reportId)
        {
            return await _reports.Find(r => r.ReportId == reportId).FirstOrDefaultAsync();
        }

        public async Task<List<Report>> GetReportsByTargetIdAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType)
        {
            if (string.IsNullOrEmpty(targetId))
            {
                // Lấy tất cả report theo loại
                return await _reports.Find(r => r.TargetType == targetType).ToListAsync();
            }
            else
            {
                // Lấy report theo loại và id cụ thể
                return await _reports.Find(r => r.TargetId == targetId && r.TargetType == targetType).ToListAsync();
            }
        }

        public async Task<List<Report>> GetReportsByReporterIdAsync(string reporterId)
        {
            return await _reports.Find(r => r.ReporterId == reporterId).ToListAsync();
        }

        public async Task<List<Report>> GetAllReportsAsync()
        {
            return await _reports.Find(_ => true).ToListAsync();
        }

        public async Task<List<Report>> GetReportsByStatusAsync(Data.Mongo.Entities.ReportStatus status)
        {
            return await _reports.Find(r => r.Status == status).ToListAsync();
        }

        public async Task<Report> UpdateReportStatusAsync(Guid reportId, Data.Mongo.Entities.ReportStatus status)
        {
            var update = Builders<Report>.Update
                .Set(r => r.Status, status)
                .Set(r => r.UpdatedAt, DateTime.UtcNow);

            await _reports.UpdateOneAsync(r => r.ReportId == reportId, update);
            return await GetReportByIdAsync(reportId) ?? throw new Exception("Report not found");
        }

        public async Task<Report> UpdateReportStatusAndNoteAsync(Guid reportId, Data.Mongo.Entities.ReportStatus status, string note)
        {
            var update = Builders<Report>.Update
                .Set(r => r.Status, status)
                .Set(r => r.UpdatedAt, DateTime.UtcNow)
                .Set("Note", note);

            await _reports.UpdateOneAsync(r => r.ReportId == reportId, update);
            return await GetReportByIdAsync(reportId) ?? throw new Exception("Report not found");
        }

        public async Task<bool> DeleteReportAsync(Guid reportId)
        {
            var result = await _reports.DeleteOneAsync(r => r.ReportId == reportId);
            return result.DeletedCount > 0;
        }

        public async Task<User?> GetUserByAccountId(string accountId)
        {
            return await _users.Find(u => u.AccountId == accountId).FirstOrDefaultAsync();
        }
    }
} 