using Data.Mongo.Entities;

namespace EventService.Application.Interfaces
{
    public interface IFundRepository
    {
        Task<EventFund?> CreateEventFundAsync(EventFund eventFund);
        Task<EventFund?> GetEventFundByEventIdAsync(Guid eventId);
        Task<bool> UpdateEventFundAsync(EventFund eventFund);
        Task<bool> DeleteEventFundAsync(Guid eventId);
    }
} 