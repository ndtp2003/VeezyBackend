using Data.Mongo;
using Data.Mongo.Entities;
using EventService.Application.Interfaces;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace EventService.Infrastructure.Repositories
{
    public class EventRepository : IEventRepository
    {
        private readonly IMongoCollection<Event> _events;

        public EventRepository(IOptions<MongoDbSettings> settings)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _events = database.GetCollection<Event>("Events");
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

        public async Task<List<Event>> GetEventsByCreatorAsync(string creatorId)
        {
            return await _events.Find(e => e.CreatedBy == creatorId).ToListAsync();
        }

        public async Task<List<Event>> GetPendingEventsAsync()
        {
            return await _events.Find(e => !e.IsApproved && !e.IsCancelled && e.IsActive).ToListAsync();
        }

        public async Task<Event> UpdateEventAsync(Event @event)
        {
            await _events.ReplaceOneAsync(e => e.EventId == @event.EventId, @event);
            return @event;
        }

        public async Task<List<Event>> GetApprovedEventsAsync()
        {
            return await _events.Find(e => e.IsApproved && !e.IsCancelled && e.IsActive).ToListAsync();
        }

        public async Task<List<Event>> GetRejectedEventsAsync()
        {
            return await _events.Find(e => !e.IsApproved && !e.IsCancelled && e.RejectionReason != null).ToListAsync();
        }

        public async Task<List<Event>> GetEventsByCategoryAsync(string categoryId)
        {
            return await _events.Find(e => e.CategoryIds.Contains(categoryId) && e.IsApproved && !e.IsCancelled && e.IsActive).ToListAsync();
        }

        public async Task<List<Event>> SearchEventsAsync(string searchTerm)
        {
            var filter = Builders<Event>.Filter.Or(
                Builders<Event>.Filter.Regex(e => e.EventName, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                Builders<Event>.Filter.Regex(e => e.EventDescription, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")),
                Builders<Event>.Filter.AnyIn(e => e.Tags, new[] { searchTerm })
            );

            return await _events.Find(filter & Builders<Event>.Filter.Eq(e => e.IsApproved, true)
                                           & Builders<Event>.Filter.Eq(e => e.IsCancelled, false)
                                           & Builders<Event>.Filter.Eq(e => e.IsActive, true))
                               .ToListAsync();
        }
    }
} 