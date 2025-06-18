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

        //new methods for event managers and collaborators
        Task<ApiResponse<bool>> AddEventManagerToEventAsync(Guid eventId, string newEMId, string eventOwner);
        Task<ApiResponse<bool>> AddEventCollaboratorToEventAsync(Guid eventId, string newECId, string eventOwner);
        Task<ApiResponse<bool>> DeleteEventManagerAsync(string id);
        Task<ApiResponse<bool>> DeleteEventCollaboratorAsync(string id);
        Task<List<Event>> GetEventsByEventManagerAsync(string accountId);
        Task<List<EventCollaboratorResponseDto>> GetEventCollaboratorsByEventIdAsync(string eventId);
        Task<List<EventManagerResponseDto>> GetEventManagersByEventIdAsync(string eventId);
        //Task<List<EventManagerResponseDto>> GetEventManagerByIdAsync(string id);

        // Comment methods
        Task<ApiResponse<CommentResponseDto>> CreateCommentAsync(CreateCommentDto createCommentDto, string accountId);
        Task<ApiResponse<CommentResponseDto>> UpdateCommentAsync(Guid commentId, UpdateCommentDto updateCommentDto, string accountId, bool isAdmin);
        Task<ApiResponse<bool>> DeleteCommentAsync(Guid commentId, string accountId);
        Task<ApiResponse<List<CommentResponseDto>>> GetCommentsByEventIdAsync(string eventId);
        Task<ApiResponse<CommentResponseDto>> GetCommentByIdAsync(Guid commentId);

        // Report methods
        Task<ApiResponse<ReportResponseDto>> ReportEventAsync(Guid eventId, ReportEventDto reportDto, string reporterId);
        Task<ApiResponse<ReportResponseDto>> ReportEventManagerAsync(string eventManagerId, ReportEventManagerDto reportDto, string reporterId);
        Task<ApiResponse<ReportResponseDto>> ReportCommentAsync(Guid commentId, ReportCommentDto reportDto, string reporterId);
        Task<ApiResponse<List<ReportResponseDto>>> GetReportsByTargetIdAsync(string targetId, ReportTargetType targetType);
        Task<ApiResponse<List<ReportResponseDto>>> GetReportsByReporterIdAsync(string reporterId);
        Task<ApiResponse<List<ReportResponseDto>>> GetAllReportsAsync();
        Task<ApiResponse<ReportResponseDto>> UpdateReportStatusAsync(Guid reportId, ReportStatus status);
    }
} 