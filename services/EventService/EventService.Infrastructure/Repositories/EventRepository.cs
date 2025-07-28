using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using EventService.Domain.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Bson;
using SharedPref.Enums;
using EventService.Application.DTOs.Responses;
using EventService.Application.Mappings;
using EventService.Application.Common;
using System.Linq;

namespace EventService.Infrastructure.Repositories
{
    public class EventRepository : IEventRepository
    {
        private readonly IMongoCollection<Event> _events;
        private readonly IMongoCollection<Category> _categories;
        private readonly IMongoCollection<Account> _accounts;
        private readonly IMongoCollection<User> _user;
        private readonly IMongoCollection<EventManager> _eventManagers;
        private readonly IMongoCollection<EventCollaborator> _eventCollabs;
        private readonly IMongoCollection<Attendance> _attendances;
        private readonly IMongoCollection<Report> _reports;
        private readonly IMongoCollection<Comment> _comments;
        private readonly IMongoCollection<EventFund> _funds;
        private readonly IMongoCollection<News> _news;

        public EventRepository(IOptions<MongoDbSettings> settings)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _events = database.GetCollection<Event>("Events");
            _categories = database.GetCollection<Category>("Categories");
            _accounts = database.GetCollection<Account>("Accounts");
            _user = database.GetCollection<User>("Users");
            _eventManagers = database.GetCollection<EventManager>("EventManagers");
            _eventCollabs = database.GetCollection<EventCollaborator>("EventCollaborators");
            _attendances = database.GetCollection<Attendance>("Attendances");
            _reports = database.GetCollection<Report>("Reports");
            _comments = database.GetCollection<Comment>("Comments");
            _funds = database.GetCollection<EventFund>("EventFunds");
            _news = database.GetCollection<News>("News");
        }

        public async Task<Account?> GetAccountByAccountId(string accountId)
        {
            return await _accounts.Find(a => a.AccountId.ToString() == accountId).FirstOrDefaultAsync()
                   ?? throw new KeyNotFoundException($"Account with ID {accountId} not found.");
        }

        public async Task<Event> CreateEventAsync(Event @event)
        {
            await _events.InsertOneAsync(@event);
            return @event;
        }
        public async Task<EventManager> CreateEventManagerAsync(EventManager em)
        {
            await _eventManagers.InsertOneAsync(em);
            return em;
        }
        /*public async Task<List<Event>> GetEventsByEventManagerAsync(string accountId)
        {
            return await _events.Find(e => e.CreatedBy == creatorId).ToListAsync();
        }*/

        public async Task<List<Event>> GetEventsByEventManagerAsync(string accountId)
        {
            var eventManagers = await _eventManagers.Find(em => em.AccountId == accountId).ToListAsync();
            var eventIds = eventManagers.Select(em => Guid.Parse(em.EventId)).ToList();
            return await _events.Find(e => eventIds.Contains(e.EventId)).ToListAsync();
        }
        /*public async Task<List<EventManager>> GetEventManagersByEventIdAsync(string eventId)
        {
            return await _eventManagers
                .Find(em => em.EventId == eventId)
                .ToListAsync();
        }*/

        public async Task<List<EventManagerResponseDto>> GetEventManagersByEventIdAsync(string eventId)
        {
            var eventManagers = await _eventManagers.Find(em => em.EventId == eventId).ToListAsync();
            var accountIds = eventManagers.Select(em => em.AccountId).Distinct().ToList();

            var users = await _user.Find(u => accountIds.Contains(u.AccountId)).ToListAsync();
            var accounts = await _accounts.Find(a => accountIds.Contains(a.AccountId.ToString())).ToListAsync();

            var response = (from em in eventManagers
                            join u in users on em.AccountId equals u.AccountId
                            join a in accounts on em.AccountId equals a.AccountId.ToString()
                            select EventMemberMappingProfile.MapToEventManagerResponseDto(em, u, a)).ToList();

            return response;
        }

        public async Task<bool> DeleteEventManagerAsync(string id)
        {
            var result = await _eventManagers.DeleteOneAsync(em => em.EMId.ToString() == id);
            return result.DeletedCount > 0;
        }
        public async Task<bool> DeleteEventCollaboratorAsync(string id)
        {
            var result = await _eventCollabs.DeleteOneAsync(em => em.ECId.ToString() == id);
            return result.DeletedCount > 0;
        }
        public async Task<EventCollaborator> CreateEventCollaboratorAsync(EventCollaborator ec)
        {
            await _eventCollabs.InsertOneAsync(ec);
            return ec;
        }
        public async Task<bool> CheckEventManagerExistInEvent(string eventId, string accountId)
        {
            return await _eventManagers.Find(em => em.EventId == eventId && em.AccountId == accountId).AnyAsync();
        }
        public async Task<bool> CheckEventCollaboratorExistInEvent(string eventId, string accountId)
        {
            return await _eventCollabs.Find(ec => ec.EventId.Contains(eventId) && ec.AccountId == accountId).AnyAsync();
        }
        /*public async Task<List<EventCollaborator>> GetEventCollaboratorsByEventIdAsync(string eventId)
        {
            return await _eventCollabs
                .Find(ec => ec.EventId == eventId)
                .ToListAsync();
        }*/
        public async Task<List<EventCollaboratorResponseDto>> GetEventCollaboratorsByEventIdAsync(string eventId)
        {
            var eventCollabs = await _eventCollabs.Find(ec => ec.EventId.Contains(eventId)).ToListAsync();
            var accountIds = eventCollabs.Select(ec => ec.AccountId).Distinct().ToList();

            var users = await _user.Find(u => accountIds.Contains(u.AccountId)).ToListAsync();
            var accounts = await _accounts.Find(a => accountIds.Contains(a.AccountId.ToString())).ToListAsync();

            var response = (from ec in eventCollabs
                            join u in users on ec.AccountId equals u.AccountId
                            join a in accounts on ec.AccountId equals a.AccountId.ToString()
                            select EventMemberMappingProfile.MapToEventCollaboratorResponseDto(ec, u, a)).ToList();

            return response;
        }

        public async Task<Attendance> CreateAttendanceAsync(Attendance attendance)
        {
            await _attendances.InsertOneAsync(attendance);
            return attendance;
        }

        public async Task<Attendance?> GetAttendanceAsync(string eventId, string accountId)
        {
            return await _attendances.Find(a => a.EventId == eventId && a.AccountId == accountId).FirstOrDefaultAsync();
        }

        public async Task<Event?> GetEventByIdAsync(Guid eventId)
        {
            return await _events.Find(e => e.EventId == eventId).FirstOrDefaultAsync();
        }

        public async Task<Category?> GetCategoryByIdAsync(Guid categoryId)
        {
            return await _categories.Find(c => c.CategoryId == categoryId).FirstOrDefaultAsync();
        }

        public async Task<List<Event>> GetEventsByCreatorAsync(string creatorId)
        {
            return await _events.Find(e => e.CreatedBy == creatorId).ToListAsync();
        }

        public async Task<List<Event>> GetPendingEventsAsync()
        {
            return await _events.Find(e => e.IsApproved == EventTime.Pending && !e.IsCancelled && e.IsActive).ToListAsync();
        }

        public async Task<Event> UpdateEventAsync(Event @event)
        {
            await _events.ReplaceOneAsync(e => e.EventId == @event.EventId, @event);
            return @event;
        }

        public async Task<List<Event>> GetApprovedEventsAsync()
        {
            return await _events.Find(e => e.IsApproved == EventTime.Approved && !e.IsCancelled).ToListAsync();
        }

        public async Task<List<Event>> GetRejectedEventsAsync()
        {
            return await _events.Find(e => e.IsApproved == EventTime.Rejected && !e.IsCancelled).ToListAsync();
        }

        public async Task<List<Event>> GetEventsByCategoryAsync(string categoryId)
        {
            return await _events.Find(e => e.CategoryIds.Contains(categoryId) && e.IsApproved == EventTime.Approved && !e.IsCancelled && e.IsActive).ToListAsync();
        }

        public async Task<List<Event>> SearchEventsAsync(EventSearchCriteria criteria)
        {
            var builder = Builders<Event>.Filter;
            var filters = new List<FilterDefinition<Event>>();

            // Tìm theo từ khóa trong tên và mô tả
            if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
            {
                var searchRegex = new BsonRegularExpression(criteria.SearchTerm, "i");
                filters.Add(builder.Or(
                    builder.Regex(e => e.EventName, searchRegex),
                    builder.Regex(e => e.EventDescription, searchRegex)
                ));
            }

            // Tìm theo tags
            if (criteria.Tags != null && criteria.Tags.Any())
            {
                var tagFilters = criteria.Tags.Select(tag =>
                    builder.AnyEq(e => e.Tags, tag.ToLower()));
                filters.Add(builder.Or(tagFilters.ToArray()));
            }

            // Tìm theo location
            if (!string.IsNullOrWhiteSpace(criteria.Location))
            {
                var locationRegex = new BsonRegularExpression(criteria.Location, "i");
                filters.Add(builder.Regex(e => e.EventLocation, locationRegex));
            }

            // Tìm theo thời gian
            if (criteria.StartFrom.HasValue)
            {
                filters.Add(builder.Gte(e => e.StartAt, criteria.StartFrom.Value));
            }
            if (criteria.StartTo.HasValue)
            {
                filters.Add(builder.Lte(e => e.StartAt, criteria.StartTo.Value));
            }

            // Tìm theo categories
            if (criteria.CategoryIds != null && criteria.CategoryIds.Any())
            {
                filters.Add(builder.AnyIn(e => e.CategoryIds, criteria.CategoryIds));
            }

            // Lọc theo trạng thái
            if (criteria.IsApproved.HasValue)
            {
                filters.Add(builder.Eq(e => e.IsApproved == EventTime.Approved, criteria.IsApproved.Value));
            }
            if (criteria.IsActive.HasValue)
            {
                filters.Add(builder.Eq(e => e.IsActive, criteria.IsActive.Value));
            }

            // Chỉ lấy sự kiện sắp diễn ra
            if (criteria.OnlyUpcoming)
            {
                filters.Add(builder.Gt(e => e.EndAt, DateTime.UtcNow));
            }

            // Mặc định không lấy các sự kiện đã hủy
            filters.Add(builder.Eq(e => e.IsCancelled, false));

            var combinedFilter = filters.Any()
                ? builder.And(filters)
                : builder.Empty;

            return await _events
                .Find(combinedFilter)
                .SortBy(e => e.StartAt)
                .ToListAsync();
        }

        public async Task<List<Event>> GetAllEventsAsync()
        {
            return await _events.Find(_ => true).ToListAsync();
        }

        public async Task<List<Event>> GetCanceledEventsAsync()
        {
            return await _events.Find(e => e.IsCancelled == true).ToListAsync();
        }

        public async Task<List<Event>> GetEventsByAccountIdAsync(string accountId)
        {
            return await _events.Find(e => e.CreatedBy == accountId).ToListAsync();
        }
        public async Task<bool> CheckUserExist(string userId)
        {
            return await _user.Find(u => u.UserId.ToString() == userId).AnyAsync();
        }

        // Report methods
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
            return await _reports.Find(r => r.TargetId == targetId && r.TargetType == targetType).ToListAsync();
        }

        public async Task<List<Report>> GetReportsByReporterIdAsync(string reporterId)
        {
            return await _reports.Find(r => r.ReporterId == reporterId).ToListAsync();
        }

        public async Task<List<Report>> GetAllReportsAsync()
        {
            return await _reports.Find(_ => true).ToListAsync();
        }

        public async Task<Report> UpdateReportStatusAsync(Guid reportId, Data.Mongo.Entities.ReportStatus status)
        {
            var update = Builders<Report>.Update
                .Set(r => r.Status, status)
                .Set(r => r.UpdatedAt, DateTime.UtcNow);

            await _reports.UpdateOneAsync(r => r.ReportId == reportId, update);
            return await GetReportByIdAsync(reportId) ?? throw new Exception("Report not found");
        }

        public async Task<Comment?> GetCommentByIdAsync(Guid commentId)
        {
            return await _comments.Find(c => c.CommentId == commentId).FirstOrDefaultAsync();
        }

        public async Task<List<Comment>> GetCommentsByEventIdAsync(string eventId)
        {
            return await _comments.Find(c => c.EventId == eventId).ToListAsync();
        }

        public async Task<Comment> CreateCommentAsync(Comment comment)
        {
            await _comments.InsertOneAsync(comment);
            return comment;
        }

        public async Task<Comment> UpdateCommentAsync(Guid commentId, string content)
        {
            var update = Builders<Comment>.Update
                .Set(c => c.Content, content)
                .Set(c => c.UpdatedAt, DateTime.UtcNow);

            await _comments.UpdateOneAsync(c => c.CommentId == commentId, update);
            return await GetCommentByIdAsync(commentId);
        }

        public async Task<bool> DeleteCommentAsync(Guid commentId)
        {
            var result = await _comments.DeleteOneAsync(c => c.CommentId == commentId);
            return result.DeletedCount > 0;
        }

        /*public async Task<EventManager?> GetEventManagerByIdAsync(string eventManagerId)
        {
            return await _eventManagers.Find(em => em.EMId.ToString() == eventManagerId).FirstOrDefaultAsync();
        }*/

        public async Task<EventCollaborator?> GetEventCollaboratorByAccountIdAsync(string accountId)
        {
            return await _eventCollabs.Find(ec => ec.AccountId == accountId).FirstOrDefaultAsync();
        }

        public async Task<EventCollaborator> UpdateEventCollaboratorAsync(EventCollaborator eventCollaborator)
        {
            await _eventCollabs.ReplaceOneAsync(ec => ec.ECId == eventCollaborator.ECId, eventCollaborator);
            return eventCollaborator;
        }

        // New methods for collaborator management
        public async Task<PaginatedResponseDto<UserResponseDto>> GetCollaboratorsByEventManagerAsync(string eventManagerId, int page, int pageSize)
        {
            var skip = (page - 1) * pageSize;

            // Get total count for pagination
            var totalItems = await _eventCollabs.CountDocumentsAsync(ec => ec.AddedBy == eventManagerId);
            var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            // Get paginated collaborators
            var eventCollabs = await _eventCollabs
                .Find(ec => ec.AddedBy == eventManagerId)
                .Skip(skip)
                .Limit(pageSize)
                .ToListAsync();

            var accountIds = eventCollabs.Select(ec => ec.AccountId).Distinct().ToList();

            // Get Users directly (not via EventCollaborator data)
            var users = await _user.Find(u => accountIds.Contains(u.AccountId)).ToListAsync();

            var responseItems = (from ec in eventCollabs
                                 join u in users on ec.AccountId equals u.AccountId
                                 select new UserResponseDto
                                 {
                                     ECId = ec.ECId, // EventCollaborator ID
                                     UserId = u.UserId,
                                     AccountId = u.AccountId,
                                     FullName = u.FullName,
                                     Phone = u.Phone,
                                     Email = u.Email,
                                     AvatarUrl = u.AvatarUrl,
                                     Gender = u.Gender,
                                     Dob = u.Dob,
                                     Location = u.Location,
                                     CreatedAt = u.CreatedAt
                                 }).ToList();

            return new PaginatedResponseDto<UserResponseDto>
            {
                Items = responseItems,
                TotalItems = (int)totalItems,
                TotalPages = totalPages,
                CurrentPage = page,
                HasNextPage = page < totalPages,
                HasPreviousPage = page > 1
            };
        }

        public async Task<EventCollaboratorResponseDto?> GetEventCollaboratorByECIdAsync(string ecId)
        {
            var eventCollaborator = await _eventCollabs.Find(ec => ec.ECId.ToString() == ecId).FirstOrDefaultAsync();

            if (eventCollaborator == null)
                return null;

            var user = await _user.Find(u => u.AccountId == eventCollaborator.AccountId).FirstOrDefaultAsync();
            var account = await _accounts.Find(a => a.AccountId.ToString() == eventCollaborator.AccountId).FirstOrDefaultAsync();

            if (user == null || account == null)
                return null;

            return EventMemberMappingProfile.MapToEventCollaboratorResponseDto(eventCollaborator, user, account);
        }

        public async Task<bool> RemoveCollaboratorFromEventAsync(string eventId, string collaboratorAccountId)
        {
            // ✅ BUSINESS LOGIC: Remove collaborator from specific event
            // 1. Xóa Attendance record cho event cụ thể  
            // 2. Xóa eventId khỏi EventId list trong EventCollaborator

            var eventCollaborator = await _eventCollabs.Find(ec => ec.AccountId == collaboratorAccountId).FirstOrDefaultAsync();

            if (eventCollaborator == null)
                return false;

            // Remove eventId from the list
            if (eventCollaborator.EventId.Contains(eventId))
            {
                eventCollaborator.EventId.Remove(eventId);

                // Update EventCollaborator với list mới (KHÔNG xóa record)
                await _eventCollabs.ReplaceOneAsync(ec => ec.ECId == eventCollaborator.ECId, eventCollaborator);

                // Xóa Attendance record cho event cụ thể
                await DeleteAttendanceAsync(eventId, collaboratorAccountId);

                return true;
            }

            return false; // EventId not found in collaborator's list
        }

        public async Task<bool> DeleteAttendanceAsync(string eventId, string accountId)
        {
            var result = await _attendances.DeleteOneAsync(a => a.EventId == eventId && a.AccountId == accountId);
            return result.DeletedCount > 0;
        }

        public async Task<bool> DeleteAllAttendanceByAccountIdAsync(string accountId)
        {
            var result = await _attendances.DeleteManyAsync(a => a.AccountId == accountId);
            return result.DeletedCount > 0;
        }

        public async Task<EventManager?> GetEventManagerByIdAsync(string emId)
        {
            return await _eventManagers.Find(em => em.EMId.ToString() == emId).FirstOrDefaultAsync();
        }

        public async Task<EventManager?> GetEventManagerByEventAndAccountAsync(string eventId, string accountId)
        {
            return await _eventManagers.Find(em => em.EventId == eventId && em.AccountId == accountId).FirstOrDefaultAsync();
        }

        // NEW: Get events assigned to collaborator
        public async Task<List<Event>> GetEventsByCollaboratorAsync(string collaboratorAccountId)
        {
            // Get EventCollaborator record for this account
            var eventCollaborator = await _eventCollabs.Find(ec => ec.AccountId == collaboratorAccountId).FirstOrDefaultAsync();

            if (eventCollaborator == null || !eventCollaborator.EventId.Any())
                return new List<Event>();

            // Convert string eventIds to Guid
            var eventIds = eventCollaborator.EventId.Select(id => Guid.Parse(id)).ToList();

            // Get events and return only approved, active events
            var events = await _events.Find(e => eventIds.Contains(e.EventId)
                                                && e.IsApproved == EventTime.Approved
                                                && e.IsCancelled != true).ToListAsync();
            return events;
        }
        public async Task<List<Comment>> GetCommentsByUserIdAsync(string userId)
        {
            return await _comments.Find(c => c.UserId == userId).ToListAsync();
        }
        public async Task<List<Comment>> GetAllCommentsAsync()
        {
            return await _comments.Find(c => true).ToListAsync();
        }

        public Task DeleteReportsByTargetIdAndTypeAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType)
        {
            throw new NotImplementedException();
        }

        public async Task<(bool Success, string? ErrorMessage)> DeleteEventAsync(Guid eventId)
        {
            // Kiểm tra điều kiện xóa event
            var (canDelete, errorMessage) = await CanDeleteEventAsync(eventId);
            if (!canDelete)
            {
                return (false, errorMessage);
            }

            var result = await _events.DeleteOneAsync(e => e.EventId == eventId);
            return (result.DeletedCount > 0, null);
        }

        public async Task<long> DeleteCommentsByEventIdAsync(string eventId)
        {
            var result = await _comments.DeleteManyAsync(c => c.EventId == eventId);
            return result.DeletedCount;
        }


        public async Task<Event> HideEventAsync(Guid eventId)
        {
            var update = Builders<Event>.Update.Set(e => e.IsActive, false);
            await _events.UpdateOneAsync(e => e.EventId == eventId, update);
            return await _events.Find(e => e.EventId == eventId).FirstOrDefaultAsync();
        }

        public async Task<Event> ShowEventAsync(Guid eventId)
        {
            var update = Builders<Event>.Update.Set(e => e.IsActive, true);
            await _events.UpdateOneAsync(e => e.EventId == eventId, update);
            return await _events.Find(e => e.EventId == eventId).FirstOrDefaultAsync();
        }

        public async Task<string?> GetUserNameByIdAsync(string userId)
        {
            return await _user.Find(u => u.UserId.ToString() == userId)
                .Project(u => u.FullName)
                .FirstOrDefaultAsync();

        }

        public async Task<User> GetUserByAccountIdAsync(string accountId)
        {
            return await _user.Find(u => u.AccountId.ToString() == accountId)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Event>> GetHomeEventsAsync()
        {
            return await _events.Find(e => e.IsApproved == EventTime.Approved && !e.IsCancelled && e.IsActive).ToListAsync();
        }

        public async Task<bool> IncrementSoldTicketsCountAsync(Guid eventId, int incrementAmount = 1)
        {
            var update = Builders<Event>.Update.Inc(e => e.SoldTicketsCount, incrementAmount);
            var result = await _events.UpdateOneAsync(e => e.EventId == eventId, update);
            return result.ModifiedCount > 0;
        }

        public async Task<bool> DecrementSoldTicketsCountAsync(Guid eventId, int decrementAmount = 1)
        {
            var update = Builders<Event>.Update.Inc(e => e.SoldTicketsCount, -decrementAmount);
            var result = await _events.UpdateOneAsync(e => e.EventId == eventId, update);
            return result.ModifiedCount > 0;
        }

        public async Task<(bool CanDelete, string? ErrorMessage)> CanDeleteEventAsync(Guid eventId)
        {
            var @event = await GetEventByIdAsync(eventId);
            if (@event == null)
            {
                return (false, "Event không tồn tại");
            }

            // Kiểm tra xem event đã bán được vé nào chưa
            if (@event.SoldTicketsCount > 0)
            {
                return (false, $"Không thể xóa event vì đã bán được {@event.SoldTicketsCount} vé");
            }

            // Kiểm tra xem event đã tới ngày bắt đầu chưa
            if (@event.StartAt <= DateTime.UtcNow)
            {
                return (false, "Không thể xóa event vì đã tới ngày bắt đầu");
            }

            return (true, null);
        }
        public async Task<List<Event>> GetCompletedEventsByUserAsync(string userId)
        {
            var events = await _events.Find(e => e.CreatedBy == userId && e.EndAt < DateTime.UtcNow && e.IsApproved == EventTime.Approved && !e.IsCancelled).ToListAsync();
            return events;
        }
        public async Task<List<Event>> GetCompletedEventsAsync()
        {
            var events = await _events.Find(e => e.EndAt < DateTime.UtcNow && e.IsApproved == EventTime.Approved && !e.IsCancelled).ToListAsync();
            return events;
        }
        public async Task<bool> IsEnableWithdrawal(Guid eventId)
        {
            var fund = await _funds.Find(f => f.EventId == eventId).FirstOrDefaultAsync();
            if (fund.IsWithdrawalEnabled)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        // NEW: Global search methods
        public async Task<List<Event>> SearchEventsByKeywordAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return new List<Event>();

            // Split search term into keywords for AND logic
            var keywords = searchTerm.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            
            var builder = Builders<Event>.Filter;
            var filters = new List<FilterDefinition<Event>>();

            // Base filter: only approved and active events
            filters.Add(builder.Eq(e => e.IsApproved, EventTime.Approved));
            filters.Add(builder.Eq(e => e.IsActive, true));
            filters.Add(builder.Eq(e => e.IsCancelled, false));

            // For each keyword, create OR filter across multiple fields
            var keywordFilters = new List<FilterDefinition<Event>>();
            foreach (var keyword in keywords)
            {
                var regex = new BsonRegularExpression(keyword, "i"); // Case insensitive
                
                // Search in EventName, EventDescription, EventLocation, Tags
                var keywordFilter = builder.Or(
                    builder.Regex(e => e.EventName, regex),
                    builder.Regex(e => e.EventDescription, regex),
                    builder.Regex(e => e.EventLocation, regex),
                    builder.AnyEq(e => e.Tags, keyword)
                );
                keywordFilters.Add(keywordFilter);
            }

            // Combine all keyword filters with AND logic
            if (keywordFilters.Any())
            {
                filters.Add(builder.And(keywordFilters));
            }

            // Also search in CategoryNames
            var categories = await _categories.Find(_ => true).ToListAsync();
            var categoryKeywordFilters = new List<FilterDefinition<Event>>();
            
            foreach (var keyword in keywords)
            {
                var matchingCategories = categories.Where(c => 
                    c.CategoryName.ToLower().Contains(keyword.ToLower())).ToList();
                
                if (matchingCategories.Any())
                {
                    var categoryIds = matchingCategories.Select(c => c.CategoryId.ToString()).ToList();
                    categoryKeywordFilters.Add(builder.AnyIn(e => e.CategoryIds, categoryIds));
                }
            }

            if (categoryKeywordFilters.Any())
            {
                filters.Add(builder.Or(categoryKeywordFilters));
            }

            var combinedFilter = builder.And(filters);
            
            return await _events
                .Find(combinedFilter)
                .SortByDescending(e => e.StartAt)
                .ToListAsync();
        }

        public async Task<List<News>> SearchNewsByKeywordAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return new List<News>();

            // Split search term into keywords for AND logic
            var keywords = searchTerm.ToLower().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            
            var builder = Builders<News>.Filter;
            var filters = new List<FilterDefinition<News>>();

            // Base filter: only approved and active news
            filters.Add(builder.Eq(n => n.IsApprove, NewsStatus.Approved));
            filters.Add(builder.Eq(n => n.Status, true));

            // For each keyword, create OR filter across multiple fields
            var keywordFilters = new List<FilterDefinition<News>>();
            foreach (var keyword in keywords)
            {
                var regex = new BsonRegularExpression(keyword, "i"); // Case insensitive
                
                // Search in NewsTitle, NewsDescription, NewsContent
                var keywordFilter = builder.Or(
                    builder.Regex(n => n.NewsTitle, regex),
                    builder.Regex(n => n.NewsDescription, regex),
                    builder.Regex(n => n.NewsContent, regex)
                );
                keywordFilters.Add(keywordFilter);
            }

            // Combine all keyword filters with AND logic
            if (keywordFilters.Any())
            {
                filters.Add(builder.And(keywordFilters));
            }

            var combinedFilter = builder.And(filters);
            
            return await _news
                .Find(combinedFilter)
                .SortByDescending(n => n.CreatedAt)
                .ToListAsync();
        }
    }
} 