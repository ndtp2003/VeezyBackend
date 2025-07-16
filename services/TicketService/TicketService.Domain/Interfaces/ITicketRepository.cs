using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Data.Mongo.Entities;

namespace TicketService.Domain.Interfaces
{
    public interface ITicketRepository
    {
        Task<Ticket> GetByIdAsync(string id);
        Task<string> GetTicketNameAsync(string id);
        Task<string> GetEventNameAsync(string id);
        Task<IEnumerable<Ticket>> GetAllAsync(int pageNumber, int pageSize);
        Task<IEnumerable<Ticket>> GetByEventIdAsync(string eventId, int pageNumber, int pageSize);
        Task<Ticket> CreateAsync(Ticket ticket);
        Task<Ticket> UpdateAsync(Ticket ticket);
        Task<bool> DeleteAsync(string id);
        Task<IEnumerable<Ticket>> SearchAsync(
            string searchTerm,
            string eventId,
            decimal? minPrice,
            decimal? maxPrice,
            int pageNumber,
            int pageSize);
        Task<int> GetTotalCountAsync();
        Task<int> GetTotalCountByEventIdAsync(string eventId);
        Task<Event?> GetEventByIdAsync(string eventId);

        // ✅ NEW: Atomic operations to prevent race conditions
        Task<bool> ReserveTicketsAsync(Guid ticketId, int quantity);
        Task<bool> RestoreTicketsAsync(Guid ticketId, int quantity);
        Task<List<Ticket>> GetTicketsByIdsAsync(List<Guid> ticketIds);
        Task<Dictionary<Guid, bool>> BulkReserveTicketsAsync(Dictionary<Guid, int> reservations);
    }
} 