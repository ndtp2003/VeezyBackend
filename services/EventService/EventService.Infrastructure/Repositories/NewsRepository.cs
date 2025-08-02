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

            // If searching by author name, find users first then filter news
            if (!string.IsNullOrWhiteSpace(filter.AuthorFullName))
            {
                var authorNameRegex = new Regex(filter.AuthorFullName, RegexOptions.IgnoreCase);
                
                // Step 1: Find users by fullName
                var matchingUsers = await _users.Find(u => authorNameRegex.IsMatch(u.FullName ?? "")).ToListAsync();
                var matchingUserIds = matchingUsers.Select(u => u.UserId.ToString()).ToList();
                
                
                if (!matchingUserIds.Any())
                {
                    return new List<News>(); // No users found with that name
                }
                
                // Step 2: Build filter for news with matching userIds
                var builder = Builders<News>.Filter;
                var filterDefinition = builder.And(
                    builder.Eq(n => n.IsApprove, NewsStatus.Approved),
                    builder.Eq(n => n.Status, true),
                    builder.In(n => n.AuthorId, matchingUserIds)
                );

                // Add other filters
                if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
                {
                    var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                    var searchFilter = builder.Or(
                        builder.Regex(n => n.NewsTitle, searchRegex),
                        builder.Regex(n => n.NewsDescription, searchRegex),
                        builder.Regex(n => n.NewsContent, searchRegex)
                    );
                    filterDefinition = builder.And(filterDefinition, searchFilter);
                }

                if (!string.IsNullOrWhiteSpace(filter.EventId))
                    filterDefinition = builder.And(filterDefinition, builder.Eq(n => n.EventId, filter.EventId));

                if (!string.IsNullOrWhiteSpace(filter.AuthorId))
                    filterDefinition = builder.And(filterDefinition, builder.Eq(n => n.AuthorId, filter.AuthorId));

                var sortDefinition = filter.SortBy?.ToLower() switch
                {
                    "createdat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.CreatedAt) : Builders<News>.Sort.Ascending(n => n.CreatedAt),
                    "updatedat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.UpdatedAt) : Builders<News>.Sort.Ascending(n => n.UpdatedAt),
                    "newstitle" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.NewsTitle) : Builders<News>.Sort.Ascending(n => n.NewsTitle),
                    _ => Builders<News>.Sort.Descending(n => n.CreatedAt)
                };

                return await _news.Find(filterDefinition).Sort(sortDefinition).ToListAsync();
            }

            // Use simple find for other filters (no author name search)
            var simpleBuilder = Builders<News>.Filter;
            var simpleFilterDefinition = simpleBuilder.And(
                simpleBuilder.Eq(n => n.IsApprove, NewsStatus.Approved),
                simpleBuilder.Eq(n => n.Status, true)
            );

            // Simple text search in news content
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                var searchFilter = simpleBuilder.Or(
                    simpleBuilder.Regex(n => n.NewsTitle, searchRegex),
                    simpleBuilder.Regex(n => n.NewsDescription, searchRegex),
                    simpleBuilder.Regex(n => n.NewsContent, searchRegex)
                );
                simpleFilterDefinition = simpleBuilder.And(simpleFilterDefinition, searchFilter);
            }

            if (!string.IsNullOrWhiteSpace(filter.EventId))
                simpleFilterDefinition = simpleBuilder.And(simpleFilterDefinition, simpleBuilder.Eq(n => n.EventId, filter.EventId));

            if (!string.IsNullOrWhiteSpace(filter.AuthorId))
                simpleFilterDefinition = simpleBuilder.And(simpleFilterDefinition, simpleBuilder.Eq(n => n.AuthorId, filter.AuthorId));

            var simpleSortDefinition = filter.SortBy?.ToLower() switch
            {
                "createdat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.CreatedAt) : Builders<News>.Sort.Ascending(n => n.CreatedAt),
                "updatedat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.UpdatedAt) : Builders<News>.Sort.Ascending(n => n.UpdatedAt),
                "newstitle" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.NewsTitle) : Builders<News>.Sort.Ascending(n => n.NewsTitle),
                _ => Builders<News>.Sort.Descending(n => n.CreatedAt)
            };

            return await _news.Find(simpleFilterDefinition).Sort(simpleSortDefinition).ToListAsync();
        }
        
        public async Task<List<News>> GetAllNewsActiveAsync(NewsFilterDto? filter = null)
        {
            if (filter == null)
            {
                return await _news.Find(n => n.IsApprove == NewsStatus.Approved && n.Status == true).ToListAsync();
            }

            // If searching by author name, find users first then filter news
            if (!string.IsNullOrWhiteSpace(filter.AuthorFullName))
            {
                var authorNameRegex = new Regex(filter.AuthorFullName, RegexOptions.IgnoreCase);
                
                // Step 1: Find users by fullName
                var matchingUsers = await _users.Find(u => authorNameRegex.IsMatch(u.FullName ?? "")).ToListAsync();
                var matchingUserIds = matchingUsers.Select(u => u.UserId.ToString()).ToList();
                
                if (!matchingUserIds.Any())
                {
                    return new List<News>(); // No users found with that name
                }
                
                // Step 2: Build filter for news with matching userIds
                var builder = Builders<News>.Filter;
                var filterDefinition = builder.And(
                    builder.Eq(n => n.IsApprove, NewsStatus.Approved),
                    builder.Eq(n => n.Status, true),
                    builder.In(n => n.AuthorId, matchingUserIds)
                );

                // Add other filters
                if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
                {
                    var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                    var searchFilter = builder.Or(
                        builder.Regex(n => n.NewsTitle, searchRegex),
                        builder.Regex(n => n.NewsDescription, searchRegex),
                        builder.Regex(n => n.NewsContent, searchRegex)
                    );
                    filterDefinition = builder.And(filterDefinition, searchFilter);
                }

                if (!string.IsNullOrWhiteSpace(filter.EventId))
                    filterDefinition = builder.And(filterDefinition, builder.Eq(n => n.EventId, filter.EventId));

                if (!string.IsNullOrWhiteSpace(filter.AuthorId))
                    filterDefinition = builder.And(filterDefinition, builder.Eq(n => n.AuthorId, filter.AuthorId));

                var sortDefinition = filter.SortBy?.ToLower() switch
                {
                    "createdat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.CreatedAt) : Builders<News>.Sort.Ascending(n => n.CreatedAt),
                    "updatedat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.UpdatedAt) : Builders<News>.Sort.Ascending(n => n.UpdatedAt),
                    "newstitle" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.NewsTitle) : Builders<News>.Sort.Ascending(n => n.NewsTitle),
                    _ => Builders<News>.Sort.Descending(n => n.CreatedAt)
                };

                return await _news.Find(filterDefinition).Sort(sortDefinition).ToListAsync();
            }

            // Use simple find for other filters (no author name search)
            var simpleBuilder = Builders<News>.Filter;
            var simpleFilterDefinition = simpleBuilder.And(
                simpleBuilder.Eq(n => n.IsApprove, NewsStatus.Approved),
                simpleBuilder.Eq(n => n.Status, true)
            );

            // Simple text search in news content
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                var searchFilter = simpleBuilder.Or(
                    simpleBuilder.Regex(n => n.NewsTitle, searchRegex),
                    simpleBuilder.Regex(n => n.NewsDescription, searchRegex),
                    simpleBuilder.Regex(n => n.NewsContent, searchRegex)
                );
                simpleFilterDefinition = simpleBuilder.And(simpleFilterDefinition, searchFilter);
            }

            if (!string.IsNullOrWhiteSpace(filter.EventId))
                simpleFilterDefinition = simpleBuilder.And(simpleFilterDefinition, simpleBuilder.Eq(n => n.EventId, filter.EventId));

            if (!string.IsNullOrWhiteSpace(filter.AuthorId))
                simpleFilterDefinition = simpleBuilder.And(simpleFilterDefinition, simpleBuilder.Eq(n => n.AuthorId, filter.AuthorId));

            var simpleSortDefinition = filter.SortBy?.ToLower() switch
            {
                "createdat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.CreatedAt) : Builders<News>.Sort.Ascending(n => n.CreatedAt),
                "updatedat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.UpdatedAt) : Builders<News>.Sort.Ascending(n => n.UpdatedAt),
                "newstitle" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.NewsTitle) : Builders<News>.Sort.Ascending(n => n.NewsTitle),
                _ => Builders<News>.Sort.Descending(n => n.CreatedAt)
            };

            return await _news.Find(simpleFilterDefinition).Sort(simpleSortDefinition).ToListAsync();
        }
        
        public async Task<List<News>> GetAllApprovedNewsAsync(NewsFilterDto? filter = null)
        {
            if (filter == null)
            {
                return await _news.Find(n => n.IsApprove == NewsStatus.Approved).ToListAsync();
            }

            // If searching by author name, find users first then filter news
            if (!string.IsNullOrWhiteSpace(filter.AuthorFullName))
            {
                var authorNameRegex = new Regex(filter.AuthorFullName, RegexOptions.IgnoreCase);
                
                // Step 1: Find users by fullName
                var matchingUsers = await _users.Find(u => authorNameRegex.IsMatch(u.FullName ?? "")).ToListAsync();
                var matchingUserIds = matchingUsers.Select(u => u.UserId.ToString()).ToList();
                
                if (!matchingUserIds.Any())
                {
                    return new List<News>(); // No users found with that name
                }
                
                // Step 2: Build filter for news with matching userIds
                var builder = Builders<News>.Filter;
                var filterDefinition = builder.And(
                    builder.Eq(n => n.IsApprove, NewsStatus.Approved),
                    builder.In(n => n.AuthorId, matchingUserIds)
                );

                // Add other filters
                if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
                {
                    var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                    var searchFilter = builder.Or(
                        builder.Regex(n => n.NewsTitle, searchRegex),
                        builder.Regex(n => n.NewsDescription, searchRegex),
                        builder.Regex(n => n.NewsContent, searchRegex)
                    );
                    filterDefinition = builder.And(filterDefinition, searchFilter);
                }

                if (!string.IsNullOrWhiteSpace(filter.EventId))
                    filterDefinition = builder.And(filterDefinition, builder.Eq(n => n.EventId, filter.EventId));

                if (!string.IsNullOrWhiteSpace(filter.AuthorId))
                    filterDefinition = builder.And(filterDefinition, builder.Eq(n => n.AuthorId, filter.AuthorId));

                var sortDefinition = filter.SortBy?.ToLower() switch
                {
                    "createdat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.CreatedAt) : Builders<News>.Sort.Ascending(n => n.CreatedAt),
                    "updatedat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.UpdatedAt) : Builders<News>.Sort.Ascending(n => n.UpdatedAt),
                    "newstitle" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.NewsTitle) : Builders<News>.Sort.Ascending(n => n.NewsTitle),
                    _ => Builders<News>.Sort.Descending(n => n.CreatedAt)
                };

                return await _news.Find(filterDefinition).Sort(sortDefinition).ToListAsync();
            }

            // Use simple find for other filters (no author name search)
            var simpleBuilder = Builders<News>.Filter;
            var simpleFilterDefinition = simpleBuilder.Eq(n => n.IsApprove, NewsStatus.Approved);

            // Simple text search in news content
            if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                var searchFilter = simpleBuilder.Or(
                    simpleBuilder.Regex(n => n.NewsTitle, searchRegex),
                    simpleBuilder.Regex(n => n.NewsDescription, searchRegex),
                    simpleBuilder.Regex(n => n.NewsContent, searchRegex)
                );
                simpleFilterDefinition = simpleBuilder.And(simpleFilterDefinition, searchFilter);
            }

            if (!string.IsNullOrWhiteSpace(filter.EventId))
                simpleFilterDefinition = simpleBuilder.And(simpleFilterDefinition, simpleBuilder.Eq(n => n.EventId, filter.EventId));

            if (!string.IsNullOrWhiteSpace(filter.AuthorId))
                simpleFilterDefinition = simpleBuilder.And(simpleFilterDefinition, simpleBuilder.Eq(n => n.AuthorId, filter.AuthorId));

            var simpleSortDefinition = filter.SortBy?.ToLower() switch
            {
                "createdat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.CreatedAt) : Builders<News>.Sort.Ascending(n => n.CreatedAt),
                "updatedat" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.UpdatedAt) : Builders<News>.Sort.Ascending(n => n.UpdatedAt),
                "newstitle" => filter.SortDescending ? Builders<News>.Sort.Descending(n => n.NewsTitle) : Builders<News>.Sort.Ascending(n => n.NewsTitle),
                _ => Builders<News>.Sort.Descending(n => n.CreatedAt)
            };

            return await _news.Find(simpleFilterDefinition).Sort(simpleSortDefinition).ToListAsync();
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
            var pipeline = new List<BsonDocument>();

            // Match stage for base filters
            var matchStage = new BsonDocument("$match", new BsonDocument());

            if (isApprove.HasValue)
                matchStage["$match"]["isApprove"] = isApprove.Value.ToString();

            if (requireActiveStatus)
                matchStage["$match"]["status"] = true;

            pipeline.Add(matchStage);

            // Lookup stage to join with users collection
            var lookupStage = new BsonDocument("$lookup", new BsonDocument
            {
                { "from", "users" },
                { "localField", "authorId" },
                { "foreignField", "_id" },
                { "as", "author" }
            });
            pipeline.Add(lookupStage);

            // Unwind stage to flatten the author array (preserve documents even if no author found)
            pipeline.Add(new BsonDocument("$unwind", new BsonDocument
            {
                { "path", "$author" },
                { "preserveNullAndEmptyArrays", true }
            }));

            // Match stage for search term (news title, description, content)
            if (filter != null && !string.IsNullOrWhiteSpace(filter.SearchTerm))
            {
                var searchRegex = new BsonRegularExpression(filter.SearchTerm, "i");
                var searchMatch = new BsonDocument("$match", new BsonDocument("$or", new BsonArray
                {
                    new BsonDocument("newsTitle", searchRegex),
                    new BsonDocument("newsDescription", searchRegex),
                    new BsonDocument("newscontent", searchRegex)
                }));
                pipeline.Add(searchMatch);
            }

            // Match stage for author fullName (separate from searchTerm)
            if (filter != null && !string.IsNullOrWhiteSpace(filter.AuthorFullName))
            {
                var fullNameRegex = new BsonRegularExpression(filter.AuthorFullName, "i");
                var fullNameMatch = new BsonDocument("$match", new BsonDocument("$and", new BsonArray
                {
                    new BsonDocument("author", new BsonDocument("$ne", null)),
                    new BsonDocument("author.fullName", fullNameRegex)
                }));
                pipeline.Add(fullNameMatch);
            }

            // Additional filters
            if (filter != null)
            {
                var additionalMatch = new BsonDocument("$match", new BsonDocument());

                if (!string.IsNullOrWhiteSpace(filter.EventId))
                {
                    additionalMatch["$match"]["eventId"] = filter.EventId;
                }

                if (!string.IsNullOrWhiteSpace(filter.AuthorId))
                {
                    additionalMatch["$match"]["authorId"] = filter.AuthorId;
                }

                // Only add the match stage if there are filters
                if (additionalMatch["$match"].AsBsonDocument.Count() > 0)
                {
                    pipeline.Add(additionalMatch);
                }
            }

            // Sort stage
            var sortStage = new BsonDocument("$sort", new BsonDocument());
            if (filter?.SortBy != null)
            {
                sortStage["$sort"][filter.SortBy] = filter.SortDescending ? -1 : 1;
            }
            else
            {
                sortStage["$sort"]["createdAt"] = -1; // Default sort by createdAt descending
            }
            pipeline.Add(sortStage);

            // Project stage to include author name (handle null author)
            var projectStage = new BsonDocument("$project", new BsonDocument
            {
                { "_id", 1 },
                { "newsId", 1 },
                { "eventId", 1 },
                { "newsDescription", 1 },
                { "newsTitle", 1 },
                { "newscontent", 1 },
                { "authorId", 1 },
                { "imageUrl", 1 },
                { "isApprove", 1 },
                { "status", 1 },
                { "createdAt", 1 },
                { "updatedAt", 1 },
                { "rejectionReason", 1 },
                { "authorName", new BsonDocument("$ifNull", new BsonArray { "$author.fullName", "" }) }
            });
            pipeline.Add(projectStage);

            var result = await _news.Aggregate<News>(pipeline).ToListAsync();
            return result;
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