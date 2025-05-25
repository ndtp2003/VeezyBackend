using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Domain.Models;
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
        
        // New methods
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetAllEventsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetCanceledEventsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByAccountIdAsync(string accountId, PaginationRequestDto pagination);
        Task<ApiResponse<EventResponseDto>> UpdateEventAsync(Guid eventId, UpdateEventDto updateEventDto, string userId);
    }
} 