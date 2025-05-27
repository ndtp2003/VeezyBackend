using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using TicketService.Domain.Interfaces;

namespace TicketService.Infrastructure.Repositories
{
    public class TicketRepository : ITicketRepository
    {
        private readonly IMongoCollection<Ticket> _tickets;
        private readonly IMongoCollection<Event> _events;

        public TicketRepository(MongoDbContext context)
        {
            _tickets = context.GetCollection<Ticket>("Tickets");
            _events = context.GetCollection<Event>("Events");
        }

        public async Task<Ticket> GetByIdAsync(string id)
        {
            return await _tickets.Find(t => t.TicketId.ToString() == id).FirstOrDefaultAsync();
        }

        public async Task<string> GetTicketNameAsync(string id)
        {
            var ticket = await _tickets.Find(t => t.TicketId.ToString() == id).FirstOrDefaultAsync();
            var name = ticket.TicketName;
            return name;
        }

        public async Task<string> GetEventNameAsync(string id)
        {
            var eventDetail = await _events.Find(e => e.EventId.ToString() == id).FirstOrDefaultAsync();
            var name = eventDetail.EventName;
            return name;
        }

        public async Task<IEnumerable<Ticket>> GetAllAsync(int pageNumber, int pageSize)
        {
            return await _tickets.Find(_ => true)
                .Skip((pageNumber - 1) * pageSize)
                .Limit(pageSize)
                .ToListAsync();
        }

        public async Task<IEnumerable<Ticket>> GetByEventIdAsync(string eventId, int pageNumber, int pageSize)
        {
            return await _tickets.Find(t => t.EventId == eventId)
                .Skip((pageNumber - 1) * pageSize)
                .Limit(pageSize)
                .ToListAsync();
        }

        public async Task<Ticket> CreateAsync(Ticket ticket)
        {
            await _tickets.InsertOneAsync(ticket);
            return ticket;
        }

        public async Task<Ticket> UpdateAsync(Ticket ticket)
        {
            await _tickets.ReplaceOneAsync(t => t.TicketId == ticket.TicketId, ticket);
            return ticket;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            var result = await _tickets.DeleteOneAsync(t => t.TicketId.ToString() == id);
            return result.DeletedCount > 0;
        }

        public async Task<IEnumerable<Ticket>> SearchAsync(
            string searchTerm,
            string eventId,
            decimal? minPrice,
            decimal? maxPrice,
            int pageNumber,
            int pageSize)
        {
            var builder = Builders<Ticket>.Filter;
            var filter = builder.Empty;

            if (!string.IsNullOrEmpty(searchTerm))
            {
                filter &= builder.Regex(t => t.TicketName, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i")) |
                         builder.Regex(t => t.TicketDescription, new MongoDB.Bson.BsonRegularExpression(searchTerm, "i"));
            }

            if (!string.IsNullOrEmpty(eventId))
            {
                filter &= builder.Eq(t => t.EventId, eventId);
            }

            if (minPrice.HasValue)
            {
                filter &= builder.Gte(t => t.TicketPrice, minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                filter &= builder.Lte(t => t.TicketPrice, maxPrice.Value);
            }

            return await _tickets.Find(filter)
                .Skip((pageNumber - 1) * pageSize)
                .Limit(pageSize)
                .ToListAsync();
        }

        public async Task<int> GetTotalCountAsync()
        {
            return (int)await _tickets.CountDocumentsAsync(_ => true);
        }

        public async Task<int> GetTotalCountByEventIdAsync(string eventId)
        {
            return (int)await _tickets.CountDocumentsAsync(t => t.EventId == eventId);
        }

        public async Task<Event?> GetEventByIdAsync(string eventId)
        {
            return await _events.Find(e => e.EventId.ToString() == eventId).FirstOrDefaultAsync();
        }
    }
} 