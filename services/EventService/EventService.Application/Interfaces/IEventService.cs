using EventService.Application.DTOs;
using Data.Mongo.Entities;

namespace EventService.Application.Interfaces
{
    public interface IEventService
    {
        Task<ApiResponse<EventResponseDto>> CreateEventAsync(CreateEventDto createEventDto, string createdBy);
        Task<ApiResponse<EventResponseDto>> GetEventByIdAsync(Guid eventId);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByCreatorAsync(string creatorId, PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetPendingEventsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<EventResponseDto>> ApproveEventAsync(Guid eventId, ApproveEventDto approveEventDto, string adminId);
        Task<ApiResponse<bool>> CancelEventAsync(Guid eventId, string userId);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetApprovedEventsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetRejectedEventsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByCategoryAsync(string categoryId, PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> SearchEventsAsync(EventSearchCriteria criteria, PaginationRequestDto pagination);
    }
} 