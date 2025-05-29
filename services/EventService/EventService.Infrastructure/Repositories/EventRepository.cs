using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using EventService.Domain.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Bson;
using SharedPref.Enums;

namespace EventService.Infrastructure.Repositories
{
    public class EventRepository : IEventRepository
    {
        private readonly IMongoCollection<Event> _events;
        private readonly IMongoCollection<Category> _categories;
        private readonly IMongoCollection<Account> _accounts;
        private readonly IMongoCollection<User> _user;

        public EventRepository(IOptions<MongoDbSettings> settings)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _events = database.GetCollection<Event>("Events");
            _categories = database.GetCollection<Category>("Categories");
            _accounts = database.GetCollection<Account>("Accounts");
            _user = database.GetCollection<User>("Users");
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
            return await _events.Find(e => e.IsApproved == EventTime.Approved && !e.IsCancelled && e.IsActive).ToListAsync();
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
    }
} 