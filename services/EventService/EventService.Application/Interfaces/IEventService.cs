using EventService.Application.DTOs;
using Data.Mongo.Entities;

namespace EventService.Application.Interfaces
{
    public interface IEventService
    {
        Task<EventResponseDto> CreateEventAsync(CreateEventDto createEventDto, string createdBy);
        Task<EventResponseDto> GetEventByIdAsync(Guid eventId);
        Task<List<EventResponseDto>> GetEventsByCreatorAsync(string creatorId);
        Task<List<EventResponseDto>> GetPendingEventsAsync();
        Task<EventResponseDto> ApproveEventAsync(Guid eventId, ApproveEventDto approveEventDto, string adminId);
        Task<bool> CancelEventAsync(Guid eventId, string userId);
        Task<List<EventResponseDto>> GetApprovedEventsAsync();
        Task<List<EventResponseDto>> GetRejectedEventsAsync();
        Task<List<EventResponseDto>> GetEventsByCategoryAsync(string categoryId);
        Task<List<EventResponseDto>> SearchEventsAsync(EventSearchCriteria criteria);
    }
} 