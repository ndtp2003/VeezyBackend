using Data.Mongo.Entities;

namespace EventService.Application.Interfaces
{
    public interface IEventRepository
    {
        Task<Event> CreateEventAsync(Event @event);
        Task<Event?> GetEventByIdAsync(Guid eventId);
        Task<List<Event>> GetEventsByCreatorAsync(string creatorId);
        Task<List<Event>> GetPendingEventsAsync();
        Task<Event> UpdateEventAsync(Event @event);
        Task<List<Event>> GetApprovedEventsAsync();
        Task<List<Event>> GetRejectedEventsAsync();
        Task<List<Event>> GetEventsByCategoryAsync(string categoryId);
        Task<List<Event>> SearchEventsAsync(string searchTerm);
    }
} 