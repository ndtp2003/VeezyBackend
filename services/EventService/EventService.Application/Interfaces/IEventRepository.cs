using Data.Mongo.Entities;
using EventService.Domain.Models;

namespace EventService.Application.Interfaces
{
    public interface IEventRepository
    {
        Task<bool> CheckUserExist(string userId);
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


} 