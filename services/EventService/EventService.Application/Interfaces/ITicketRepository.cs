using Data.Mongo.Entities;

namespace EventService.Application.Interfaces
{
    public interface ITicketRepository
    {
        Task<Ticket> GetByIdAsync(Guid ticketId);
        Task<Ticket> CreateAsync(Ticket ticket);
        Task<bool> UpdateAsync(Guid ticketId, Ticket ticket);
        Task<bool> DeleteAsync(Guid ticketId);
    }
} 