using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using TicketService.Domain.Interfaces;
using System.Linq;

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

        // ✅ NEW: Atomic operations to prevent race conditions

        /// <summary>
        /// Atomically reserve tickets - decreases QuantityAvailable and increases QuantitySold
        /// Returns true if successful, false if not enough tickets available
        /// </summary>
        public async Task<bool> ReserveTicketsAsync(Guid ticketId, int quantity)
        {
            var filter = Builders<Ticket>.Filter.And(
                Builders<Ticket>.Filter.Eq(x => x.TicketId, ticketId),
                Builders<Ticket>.Filter.Gte(x => x.QuantityAvailable, quantity),
                Builders<Ticket>.Filter.Eq(x => x.Status, true) // Only active tickets
            );

            var update = Builders<Ticket>.Update
                .Inc(x => x.QuantityAvailable, -quantity)
                .Inc(x => x.QuantitySold, quantity)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            var result = await _tickets.FindOneAndUpdateAsync(filter, update);
            return result != null; // Success if found and updated
        }

        /// <summary>
        /// Atomically restore tickets - increases QuantityAvailable and decreases QuantitySold
        /// Used for expired orders or failed payments
        /// </summary>
        public async Task<bool> RestoreTicketsAsync(Guid ticketId, int quantity)
        {
            var filter = Builders<Ticket>.Filter.And(
                Builders<Ticket>.Filter.Eq(x => x.TicketId, ticketId),
                Builders<Ticket>.Filter.Gte(x => x.QuantitySold, quantity) // Ensure we don't go negative
            );

            var update = Builders<Ticket>.Update
                .Inc(x => x.QuantityAvailable, quantity)
                .Inc(x => x.QuantitySold, -quantity)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            var result = await _tickets.FindOneAndUpdateAsync(filter, update);
            return result != null;
        }

        /// <summary>
        /// Bulk load tickets by IDs for efficient processing
        /// </summary>
        public async Task<List<Ticket>> GetTicketsByIdsAsync(List<Guid> ticketIds)
        {
            if (ticketIds == null || !ticketIds.Any())
                return new List<Ticket>();

            var filter = Builders<Ticket>.Filter.In(t => t.TicketId, ticketIds);
            return await _tickets.Find(filter).ToListAsync();
        }

        /// <summary>
        /// Bulk reserve multiple ticket types atomically
        /// Returns dictionary with success status for each ticket
        /// </summary>
        public async Task<Dictionary<Guid, bool>> BulkReserveTicketsAsync(Dictionary<Guid, int> reservations)
        {
            var results = new Dictionary<Guid, bool>();

            foreach (var reservation in reservations)
            {
                var success = await ReserveTicketsAsync(reservation.Key, reservation.Value);
                results[reservation.Key] = success;

                // If any reservation fails, we need to rollback previous ones
                if (!success)
                {
                    // Rollback all successful reservations
                    foreach (var completed in results.Where(r => r.Value))
                    {
                        await RestoreTicketsAsync(completed.Key, reservations[completed.Key]);
                    }
                    
                    // Mark all as failed
                    foreach (var key in reservations.Keys)
                    {
                        results[key] = false;
                    }
                    break;
                }
            }

            return results;
        }
    }
} 