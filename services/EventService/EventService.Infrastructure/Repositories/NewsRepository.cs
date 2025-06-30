using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace EventService.Infrastructure.Repositories
{
    public class NewsRepository : INewsRepository
    {
        private readonly IMongoCollection<News> _news;
        private readonly IMongoCollection<Report> _reports;
        private readonly IMongoCollection<Follow> _follows;

        public NewsRepository(IOptions<MongoDbSettings> settings)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _news = database.GetCollection<News>("News");
            _reports = database.GetCollection<Report>("Reports");
            _follows = database.GetCollection<Follow>("Follows");
        }

        public async Task<News> CreateNewsAsync(News news)
        {
            await _news.InsertOneAsync(news);
            return news;
        }
        public async Task<News?> GetNewsByIdAsync(Guid newsId)
        {
            return await _news.Find(n => n.NewsId == newsId).FirstOrDefaultAsync();
        }
        public async Task<List<News>> GetNewsByEventAsync(string eventId)
        {
            return await _news.Find(n => n.EventId == eventId).ToListAsync();
        }
        public async Task<List<News>> GetNewsByAuthorAsync(string authorId)
        {
            return await _news.Find(n => n.AuthorId == authorId).ToListAsync();
        }
        public async Task<List<News>> GetAllNewsAsync()
        {
            return await _news.Find(_ => true).ToListAsync();
        }
        public async Task<List<News>> GetNewsByIsApproveAsync(NewsStatus isApprove)
        {
            return await _news.Find(n => n.IsApprove == isApprove).ToListAsync();
        }
        public async Task<List<News>> GetAllNewsHomeAsync()
        {
            return await _news.Find(n => n.IsApprove == NewsStatus.Approved && n.Status == true).ToListAsync();
        }
        public async Task<List<News>> GetAllNewsActiveAsync()
        {
            return await _news.Find(n => n.IsApprove == NewsStatus.Approved && n.Status == true).ToListAsync();
        }
        public async Task<News> UpdateNewsAsync(News news)
        {
            await _news.ReplaceOneAsync(n => n.NewsId == news.NewsId, news);
            return news;
        }
        public async Task<bool> DeleteNewsAsync(Guid newsId)
        {
            var result = await _news.DeleteOneAsync(n => n.NewsId == newsId);
            return result.DeletedCount > 0;
        }

        public async Task<Report> CreateNewsReportAsync(Report report)
        {
            report.TargetType = Data.Mongo.Entities.ReportTargetType.News;
            await _reports.InsertOneAsync(report);
            return report;
        }

        public async Task<Report?> GetNewsReportByIdAsync(Guid reportId)
        {
            return await _reports.Find(r => r.ReportId == reportId && r.TargetType == Data.Mongo.Entities.ReportTargetType.News).FirstOrDefaultAsync();
        }

        public async Task<List<Report>> GetNewsReportsByNewsIdAsync(string newsId)
        {
            return await _reports.Find(r => r.TargetId == newsId && r.TargetType == Data.Mongo.Entities.ReportTargetType.News).ToListAsync();
        }

        public async Task<List<Report>> GetNewsReportsByReporterIdAsync(string reporterId)
        {
            return await _reports.Find(r => r.ReporterId == reporterId && r.TargetType == Data.Mongo.Entities.ReportTargetType.News).ToListAsync();
        }

        public async Task<List<Report>> GetAllNewsReportsAsync()
        {
            return await _reports.Find(r => r.TargetType == Data.Mongo.Entities.ReportTargetType.News).ToListAsync();
        }

        public async Task<Report> UpdateNewsReportStatusAsync(Guid reportId, ReportStatus status)
        {
            var update = Builders<Report>.Update
                .Set(r => r.Status, status)
                .Set(r => r.UpdatedAt, DateTime.UtcNow);

            await _reports.UpdateOneAsync(r => r.ReportId == reportId && r.TargetType == Data.Mongo.Entities.ReportTargetType.News, update);
            return await GetNewsReportByIdAsync(reportId) ?? throw new Exception("Report not found");
        }

        public async Task<List<News>> GetNewsFromFollowedEventManagersAsync(string userId)
        {
            // Get all event managers that the user follows
            var followedEventManagers = await _follows
                .Find(f => f.FollowerId == Guid.Parse(userId) && f.IsActive == true)
                .Project(f => f.FollowingId)
                .ToListAsync();

            if (!followedEventManagers.Any())
            {
                return new List<News>();
            }

            // Get all news from followed event managers
            var news = await _news
                .Find(n => followedEventManagers.Select(id => id.ToString()).Contains(n.AuthorId) && n.IsApprove == NewsStatus.Approved && n.Status == true)
                .SortByDescending(n => n.CreatedAt)
                .ToListAsync();

            return news;
        }

        public async Task<long> DeleteNewsByEventIdAsync(string eventId)
        {
            var result = await _news.DeleteManyAsync(n => n.EventId == eventId);
            return result.DeletedCount;
        }

        public async Task DeleteReportsByTargetIdAndTypeAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType)
        {
            try
            {
                Console.WriteLine($"[NewsRepository.DeleteReportsByTargetIdAndTypeAsync] Start. TargetId: {targetId}, TargetType: {targetType}");
                
                var filter = Builders<Report>.Filter.And(
                    Builders<Report>.Filter.Eq(r => r.TargetId, targetId),
                    Builders<Report>.Filter.Eq(r => r.TargetType, targetType)
                );
                
                // Đếm số report trước khi xóa
                var countBefore = await _reports.CountDocumentsAsync(filter);
                Console.WriteLine($"[NewsRepository.DeleteReportsByTargetIdAndTypeAsync] Found {countBefore} reports to delete");
                
                var result = await _reports.DeleteManyAsync(filter);
                Console.WriteLine($"[NewsRepository.DeleteReportsByTargetIdAndTypeAsync] Deleted {result.DeletedCount} reports");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[NewsRepository.DeleteReportsByTargetIdAndTypeAsync] Error: {ex.Message}");
                throw;
            }
        }
    }
} 