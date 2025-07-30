using MongoDB.Driver;
using Data.Mongo.Entities;
using FeedbackService.Application.Interfaces;
using FeedbackService.Domain.Models;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using FeedbackService.Application.Common;

namespace FeedbackService.Infrastructure.Repositories
{
    public class ReportRepository : IReportRepository
    {
        private readonly IMongoCollection<Report> _reports;
        private readonly IMongoCollection<User> _users;
        private readonly IMongoCollection<Event> _events;
        private readonly IMongoCollection<Comment> _comments;
        private readonly IMongoCollection<News> _news;
        private readonly IMongoCollection<EventManager> _eventManagers;

        public ReportRepository(IMongoDatabase database)
        {
            _reports = database.GetCollection<Report>("Reports");
            _users = database.GetCollection<User>("Users");
            _events = database.GetCollection<Event>("Events");
            _comments = database.GetCollection<Comment>("Comments");
            _news = database.GetCollection<News>("News");
            _eventManagers = database.GetCollection<EventManager>("EventManagers");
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

        public async Task<PaginatedResponseDto<Report>> GetReportsWithFilterAsync(FeedbackService.Domain.Models.ReportFilterModel filter)
        {
            var builder = Builders<Report>.Filter;
            var filterDefinition = builder.Empty;
            
            // Search term filter - search by targetName, reporterName, reason, description
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                // Use aggregation pipeline for complex search
                var pipeline = new BsonDocument[]
                {
                    new BsonDocument("$lookup", new BsonDocument
                    {
                        { "from", "Users" },
                        { "localField", "reporterId" },
                        { "foreignField", "_id" },
                        { "as", "reporter" }
                    }),
                    new BsonDocument("$unwind", new BsonDocument
                    {
                        { "path", "$reporter" },
                        { "preserveNullAndEmptyArrays", true }
                    }),
                    new BsonDocument("$addFields", new BsonDocument
                    {
                        { "reporterName", new BsonDocument("$ifNull", new BsonArray { "$reporter.fullName", "" }) },
                        { "targetName", new BsonDocument("$ifNull", new BsonArray { "$targetName", "" }) }
                    }),
                    new BsonDocument("$match", new BsonDocument
                    {
                        { "$or", new BsonArray
                        {
                            new BsonDocument("reporterName", new BsonDocument("$regex", ".*" + filter.SearchTerm + ".*").Add("$options", "i")),
                            new BsonDocument("targetName", new BsonDocument("$regex", ".*" + filter.SearchTerm + ".*").Add("$options", "i")),
                            new BsonDocument("reason", new BsonDocument("$regex", ".*" + filter.SearchTerm + ".*").Add("$options", "i")),
                            new BsonDocument("description", new BsonDocument("$regex", ".*" + filter.SearchTerm + ".*").Add("$options", "i"))
                        }}
                    })
                };

                // Use BsonDocument instead of Report to avoid mapping conflicts
                var searchResults = await _reports.Aggregate<BsonDocument>(pipeline).ToListAsync();
                var reportIds = searchResults.Select(doc => Guid.Parse(doc["_id"].AsString)).ToList();
                
                if (reportIds.Any())
                {
                    filterDefinition = builder.In(r => r.ReportId, reportIds);
                }
                else
                {
                    // No search results found
                    return new PaginatedResponseDto<Report>(
                        new List<Report>(),
                        filter.Page,
                        filter.PageSize,
                        0
                    );
                }
            }
            
            // Target ID filter
            if (!string.IsNullOrWhiteSpace(filter.TargetId))
            {
                filterDefinition = builder.And(filterDefinition, builder.Eq(r => r.TargetId, filter.TargetId));
            }
            
            // Target Type filter
            if (filter.TargetType.HasValue)
            {
                filterDefinition = builder.And(filterDefinition, builder.Eq(r => r.TargetType, (Data.Mongo.Entities.ReportTargetType)filter.TargetType.Value));
            }
            
            // Reporter ID filter
            if (!string.IsNullOrWhiteSpace(filter.ReporterId))
            {
                filterDefinition = builder.And(filterDefinition, builder.Eq(r => r.ReporterId, filter.ReporterId));
            }
            
            // Reason filter
            if (!string.IsNullOrWhiteSpace(filter.Reason))
            {
                filterDefinition = builder.And(filterDefinition, builder.Regex(r => r.Reason, new BsonRegularExpression(filter.Reason, "i")));
            }
            
            // Status filter
            if (filter.Status.HasValue)
            {
                filterDefinition = builder.And(filterDefinition, builder.Eq(r => r.Status, (Data.Mongo.Entities.ReportStatus)filter.Status.Value));
            }
            
            // Build sort definition
            var sortDefinition = filter.SortBy?.ToLower() switch
            {
                "reportid" => filter.SortDescending ? Builders<Report>.Sort.Descending(r => r.ReportId) : Builders<Report>.Sort.Ascending(r => r.ReportId),
                "targetid" => filter.SortDescending ? Builders<Report>.Sort.Descending(r => r.TargetId) : Builders<Report>.Sort.Ascending(r => r.TargetId),
                "targettype" => filter.SortDescending ? Builders<Report>.Sort.Descending(r => r.TargetType) : Builders<Report>.Sort.Ascending(r => r.TargetType),
                "reporterid" => filter.SortDescending ? Builders<Report>.Sort.Descending(r => r.ReporterId) : Builders<Report>.Sort.Ascending(r => r.ReporterId),
                "reason" => filter.SortDescending ? Builders<Report>.Sort.Descending(r => r.Reason) : Builders<Report>.Sort.Ascending(r => r.Reason),
                "status" => filter.SortDescending ? Builders<Report>.Sort.Descending(r => r.Status) : Builders<Report>.Sort.Ascending(r => r.Status),
                "createdat" => filter.SortDescending ? Builders<Report>.Sort.Descending(r => r.CreatedAt) : Builders<Report>.Sort.Ascending(r => r.CreatedAt),
                "updatedat" => filter.SortDescending ? Builders<Report>.Sort.Descending(r => r.UpdatedAt) : Builders<Report>.Sort.Ascending(r => r.UpdatedAt),
                _ => Builders<Report>.Sort.Combine(
                    // Priority 1: Status (Pending first for all reports)
                    Builders<Report>.Sort.Ascending(r => r.Status),
                    // Priority 2: UpdatedAt (newest first, nulls last)
                    Builders<Report>.Sort.Descending(r => r.UpdatedAt),
                    // Priority 3: CreatedAt (newest first)
                    Builders<Report>.Sort.Descending(r => r.CreatedAt),
                    // Priority 4: TargetType (Event first, then News, EventManager, Comment)
                    Builders<Report>.Sort.Ascending(r => r.TargetType),
                    // Priority 5: Reason (alphabetical)
                    Builders<Report>.Sort.Ascending(r => r.Reason)
                )
            };
            
            // Execute query with pagination
            var totalItems = await _reports.CountDocumentsAsync(filterDefinition);
            var totalPages = (int)Math.Ceiling((double)totalItems / filter.PageSize);
            
            var items = await _reports.Find(filterDefinition)
                .Sort(sortDefinition)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Limit(filter.PageSize)
                .ToListAsync();
            
            return new PaginatedResponseDto<Report>(
                items,
                filter.Page,
                filter.PageSize,
                (int)totalItems
            );
        }

        public async Task<User?> GetUserByAccountId(string accountId)
        {
            return await _users.Find(u => u.AccountId == accountId).FirstOrDefaultAsync();
        }

        public async Task<string?> GetTargetNameAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType)
        {
            try
            {
                switch (targetType)
                {
                    case Data.Mongo.Entities.ReportTargetType.Event:
                        var @event = await _events.Find(e => e.EventId.ToString() == targetId).FirstOrDefaultAsync();
                        return @event?.EventName ?? "unknown";
                        
                    case Data.Mongo.Entities.ReportTargetType.Comment:
                        var comment = await _comments.Find(c => c.CommentId.ToString() == targetId).FirstOrDefaultAsync();
                        return comment?.Content?.Length > 50 ? comment.Content.Substring(0, 50) + "..." : comment?.Content ?? "unknown";
                        
                    case Data.Mongo.Entities.ReportTargetType.News:
                        var news = await _news.Find(n => n.NewsId.ToString() == targetId).FirstOrDefaultAsync();
                        return news?.NewsTitle ?? "unknown";
                        
                    case Data.Mongo.Entities.ReportTargetType.EventManager:
                            var eventManagerUser = await _users.Find(u => u.AccountId == targetId).FirstOrDefaultAsync();
                            return eventManagerUser?.FullName ?? "unknown";
                        
                    default:
                        return "unknown";
                }
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        public async Task<string?> GetReporterNameAsync(string reporterId)
        {
            try
            {
                var user = await _users.Find(u => u.UserId.ToString() == reporterId).FirstOrDefaultAsync();
                return user?.FullName ?? "unknown";
            }
            catch (Exception)
            {
                return "unknown";
            }
        }

        public async Task<List<User>> GetUsersByIdsAsync(List<string> userIds)
        {
            if (userIds == null || userIds.Count == 0) return new List<User>();
            return await _users.Find(u => userIds.Contains(u.UserId.ToString()) || userIds.Contains(u.AccountId)).ToListAsync();
        }

        public async Task<List<Event>> GetEventsByIdsAsync(List<string> eventIds)
        {
            if (eventIds == null || eventIds.Count == 0) return new List<Event>();
            return await _events.Find(e => eventIds.Contains(e.EventId.ToString())).ToListAsync();
        }

        public async Task<List<Comment>> GetCommentsByIdsAsync(List<string> commentIds)
        {
            if (commentIds == null || commentIds.Count == 0) return new List<Comment>();
            return await _comments.Find(c => commentIds.Contains(c.CommentId.ToString())).ToListAsync();
        }

        public async Task<List<News>> GetNewsByIdsAsync(List<string> newsIds)
        {
            if (newsIds == null || newsIds.Count == 0) return new List<News>();
            return await _news.Find(n => newsIds.Contains(n.NewsId.ToString())).ToListAsync();
        }
    }
} 