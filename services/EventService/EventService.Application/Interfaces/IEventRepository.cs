using Data.Mongo.Entities;

namespace EventService.Application.Interfaces
{
    public interface IEventRepository
    {
        Task<Event> CreateEventAsync(Event @event);
        Task<Event?> GetEventByIdAsync(Guid eventId);
        Task<Account?> GetAccountByAccountId(string accountId);
        Task<Category?> GetCategoryByIdAsync(Guid categoryId);
        Task<List<Event>> GetEventsByCreatorAsync(string creatorId);
        Task<List<Event>> GetPendingEventsAsync();
        Task<Event> UpdateEventAsync(Event @event);
        Task<List<Event>> GetApprovedEventsAsync();
        Task<List<Event>> GetRejectedEventsAsync();
        Task<List<Event>> GetEventsByCategoryAsync(string categoryId);
        Task<List<Event>> SearchEventsAsync(EventSearchCriteria criteria);
        
        // New methods
        Task<List<Event>> GetAllEventsAsync();
        Task<List<Event>> GetCanceledEventsAsync();
        Task<List<Event>> GetEventsByAccountIdAsync(string accountId);
    }

    public class EventSearchCriteria
    {
        public string? SearchTerm { get; set; }
        public List<string>? Tags { get; set; }
        public string? Location { get; set; }
        public DateTime? StartFrom { get; set; }
        public DateTime? StartTo { get; set; }
        public List<string>? CategoryIds { get; set; }
        public bool? IsApproved { get; set; }
        public bool? IsActive { get; set; }
        public bool OnlyUpcoming { get; set; } = true;
    }
} 