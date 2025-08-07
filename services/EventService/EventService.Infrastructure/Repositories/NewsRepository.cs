using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using EventService.Application.DTOs.Requests;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Bson;
using System.Text.RegularExpressions;

namespace EventService.Infrastructure.Repositories
{
    public class NewsRepository : INewsRepository
    {
        private readonly IMongoCollection<News> _news;
        private readonly IMongoCollection<Report> _reports;
        private readonly IMongoCollection<Follow> _follows;
        private readonly IMongoCollection<User> _users;

        public NewsRepository(IOptions<MongoDbSettings> settings)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _news = database.GetCollection<News>("News");
            _reports = database.GetCollection<Report>("Reports");
            _follows = database.GetCollection<Follow>("Follows");
            _users = database.GetCollection<User>("Users");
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
        public async Task<List<News>> GetNewsByAuthorPublicAsync(string authorId)
        {
            return await _news.Find(n => n.AuthorId == authorId && n.IsApprove == NewsStatus.Approved && n.Status == true).ToListAsync();
        }
        public async Task<List<News>> GetAllNewsAsync(NewsFilterDto? filter = null)
        {
            if (filter == null)
            {
                return await _news.Find(_ => true).ToListAsync();
            }

            return await GetNewsWithUserSearchAsync(null, filter);
        }
        
        public async Task<List<News>> GetNewsByIsApproveAsync(NewsStatus isApprove, NewsFilterDto? filter = null)
        {
            if (filter == null)
            {
                return await _news.Find(n => n.IsApprove == isApprove).ToListAsync();
            }

            return await GetNewsWithUserSearchAsync(isApprove, filter);
        }
        public async Task<List<News>> GetAllNewsHomeAsync(NewsFilterDto? filter = null)
        {
            if (filter == null)
            {
                return await _news.Find(n => n.IsApprove == NewsStatus.Approved && n.Status == true).ToListAsync();
            }

            return await GetNewsWithUserSearchAsync(NewsStatus.Approved, filter, true);
        }
        
        public async Task<List<News>> GetAllNewsActiveAsync(NewsFilterDto? filter = null)
        {
            if (filter == null)
            {
                return await _news.Find(n => n.IsApprove == NewsStatus.Approved && n.Status == true).ToListAsync();
            }

            return await GetNewsWithUserSearchAsync(NewsStatus.Approved, filter, true);
        }
        
        public async Task<List<News>> GetAllApprovedNewsAsync(NewsFilterDto? filter = null)
        {
            if (filter == null)
            {
                return await _news.Find(n => n.IsApprove == NewsStatus.Approved).ToListAsync();
            }

            return await GetNewsWithUserSearchAsync(NewsStatus.Approved, filter);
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
                var filter = Builders<Report>.Filter.And(
                    Builders<Report>.Filter.Eq(r => r.TargetId, targetId),
                    Builders<Report>.Filter.Eq(r => r.TargetType, targetType)
                );
                
                // Đếm số report trước khi xóa
                var countBefore = await _reports.CountDocumentsAsync(filter);
                var result = await _reports.DeleteManyAsync(filter);
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        private async Task<List<News>> GetNewsWithUserSearchAsync(NewsStatus? isApprove = null, NewsFilterDto? filter = null, bool requireActiveStatus = false)
        {
            var builder = Builders<News>.Filter;
            var filters = new List<FilterDefinition<News>>();

            // Base filters
            if (isApprove.HasValue)
                filters.Add(builder.Eq(n => n.IsApprove, isApprove.Value));

            if (requireActiveStatus)
                filters.Add(builder.Eq(n => n.Status, true));

            // SearchTerm filter (tìm trong news fields)
            if (filter != null && !string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                var searchFilter = builder.Or(
                    builder.Regex(n => n.NewsTitle, searchRegex),
                    builder.Regex(n => n.NewsDescription, searchRegex),
                    builder.Regex(n => n.NewsContent, searchRegex)
                );
                filters.Add(searchFilter);
            }

            // Additional filters
            if (filter != null)
            {
                if (!string.IsNullOrWhiteSpace(filter.EventId))
                {
                    filters.Add(builder.Eq(n => n.EventId, filter.EventId));
                }

                if (!string.IsNullOrWhiteSpace(filter.AuthorId))
                {
                    filters.Add(builder.Eq(n => n.AuthorId, filter.AuthorId));
                }
            }

            var combinedFilter = builder.And(filters);
            var query = _news.Find(combinedFilter);

            // Apply sorting
            if (filter?.SortBy != null)
            {
                var sortDirection = filter.SortDescending ? -1 : 1;
                switch (filter.SortBy.ToLower())
                {
                    case "createdat":
                        query = filter.SortDescending ? query.SortByDescending(n => n.CreatedAt) : query.SortBy(n => n.CreatedAt);
                        break;
                    case "newstitle":
                        query = filter.SortDescending ? query.SortByDescending(n => n.NewsTitle) : query.SortBy(n => n.NewsTitle);
                        break;
                    default:
                        query = query.SortByDescending(n => n.CreatedAt);
                        break;
                }
            }
            else
            {
                query = query.SortByDescending(n => n.CreatedAt);
            }

            var news = await query.ToListAsync();

            // AuthorFullName filter (tìm trong user fields) - cần join với User collection
            if (filter != null && !string.IsNullOrWhiteSpace(filter.AuthorFullName))
            {
                var fullNameRegex = new BsonRegularExpression(filter.AuthorFullName, "i");

                // Get users matching the fullName using MongoDB filter
                var userBuilder = Builders<User>.Filter;
                var matchingUsers = await _users.Find(userBuilder.Regex(u => u.FullName, fullNameRegex)).ToListAsync();
                var matchingUserIds = matchingUsers.Select(u => u.UserId.ToString()).ToList();

                if (matchingUserIds.Any())
                {
                    // Filter news by matching user IDs
                    news = news.Where(n => matchingUserIds.Contains(n.AuthorId)).ToList();
                }
                else
                {
                    // No matching users found
                    news = new List<News>();
                }
            }

            return news;
        }

        private async Task<List<User>> GetUsersByIds(List<string> userIds)
        {
            if (!userIds.Any()) return new List<User>();
            
            var userGuidIds = userIds.Where(id => Guid.TryParse(id, out _))
                                   .Select(id => Guid.Parse(id))
                                   .ToList();
            
            if (!userGuidIds.Any()) return new List<User>();
            
            return await _users.Find(u => userGuidIds.Contains(u.UserId)).ToListAsync();
        }
    }
} 