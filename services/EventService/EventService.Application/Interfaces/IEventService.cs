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
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByCreatorApprovedAsync(string creatorId, PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetManagedEventsAsync(string managerId, PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetPendingEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null);
        Task<ApiResponse<EventResponseDto>> ApproveEventAsync(Guid eventId, ApproveEventDto approveEventDto, string adminId);
        Task<ApiResponse<bool>> CancelEventAsync(Guid eventId, string userId);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetApprovedEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetRejectedEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByCategoryAsync(string categoryId, PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> SearchEventsAsync(EventSearchCriteria criteria, PaginationRequestDto pagination);
        
        // New methods
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetAllEventsAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetCanceledEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByAccountIdAsync(string accountId, PaginationRequestDto pagination);
        Task<ApiResponse<EventResponseDto>> UpdateEventAsync(Guid eventId, UpdateEventDto updateEventDto, string userId);

        //new methods for event managers and collaborators
        Task<ApiResponse<bool>> AddEventManagerToEventAsync(Guid eventId, string newEMId, string eventOwner);
        Task<ApiResponse<bool>> AddEventCollaboratorToEventAsync(Guid eventId, string newECId, string eventOwner);
        Task<List<Event>> GetEventsByEventManagerAsync(string accountId);
        Task<List<EventCollaboratorResponseDto>> GetEventCollaboratorsByEventIdAsync(string eventId);
        Task<List<EventManagerResponseDto>> GetEventManagersByEventIdAsync(string eventId);
        //Task<List<EventManagerResponseDto>> GetEventManagerByIdAsync(string id);

        // New methods for collaborator management
        Task<ApiResponse<PaginatedResponseDto<UserResponseDto>>> GetCollaboratorsByEventManagerAsync(string eventManagerId, int page, int pageSize);
        Task<ApiResponse<EventCollaboratorResponseDto>> GetEventCollaboratorByECIdAsync(string ecId);
        Task<ApiResponse<bool>> RemoveCollaboratorFromEventAsync(Guid eventId, string collaboratorAccountId, string requesterId);
        Task<ApiResponse<bool>> RemoveEventManagerFromEventAsync(Guid eventId, string managerAccountId, string requesterId);
        
        // NEW: Get events assigned to collaborator
        Task<ApiResponse<List<EventResponseDto>>> GetEventsByCollaboratorAsync(string collaboratorAccountId);
        
        // NEW: Send notification to event participants
        Task<ApiResponse<SendNotificationResponseDto>> SendEventNotificationAsync(Guid eventId, SendNotificationDto notificationDto, string senderId);
        Task<ApiResponse<List<EmailLogDto>>> GetEventEmailHistoryAsync(Guid eventId, PaginationRequestDto pagination);
        // Comment methods
        Task<ApiResponse<CommentResponseDto>> CreateCommentAsync(CreateCommentDto createCommentDto, string accountId);
        Task<ApiResponse<CommentResponseDto>> UpdateCommentAsync(Guid commentId, UpdateCommentDto updateCommentDto, string accountId, bool isAdmin);
        Task<ApiResponse<bool>> DeleteCommentAsync(Guid commentId, string accountId, bool isAdmin);
        Task<ApiResponse<List<CommentResponseDto>>> GetCommentsByEventIdAsync(string eventId);
        Task<ApiResponse<CommentResponseDto>> GetCommentByIdAsync(Guid commentId);
        Task<ApiResponse<List<CommentResponseDto>>> GetCommentsByUserIdAsync(string userId);
        Task<ApiResponse<List<CommentResponseDto>>> GetAllCommentsAsync();

        // Report methods
        Task<ApiResponse<ReportResponseDto>> ReportEventAsync(Guid eventId, ReportEventDto reportDto, string reporterId);
        Task<ApiResponse<ReportResponseDto>> ReportEventManagerAsync(string eventManagerId, ReportEventManagerDto reportDto, string reporterId);
        Task<ApiResponse<ReportResponseDto>> ReportCommentAsync(Guid commentId, ReportCommentDto reportDto, string reporterId);
        Task<ApiResponse<List<ReportResponseDto>>> GetReportsByTargetIdAsync(string targetId, ReportTargetType targetType);
        Task<ApiResponse<List<ReportResponseDto>>> GetReportsByReporterIdAsync(string reporterId);
        Task<ApiResponse<List<ReportResponseDto>>> GetAllReportsAsync();
        Task<ApiResponse<ReportResponseDto>> UpdateReportStatusAsync(Guid reportId, ReportStatus status);
        Task<ApiResponse<List<ReportResponseDto>>> GetReportsByStatusAsync(string status);

        // Xóa report liên quan đến comment hoặc news
        Task DeleteReportsByTargetIdAndTypeAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType);

        Task<ApiResponse<bool>> DeleteEventWithDependenciesAsync(Guid eventId, string userId, bool isAdmin);
        
        // Helper method to get user by accountId
        Task<User?> GetUserByAccountId(string accountId);
        
        // Helper method to get accountId by userId
        Task<string?> GetAccountIdByUserId(string userId);
        
        // Hide/Show event methods
        Task<ApiResponse<EventResponseDto>> HideEventAsync(Guid eventId, string userId);
        Task<ApiResponse<EventResponseDto>> ShowEventAsync(Guid eventId, string userId);

        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetHomeEventsAsync(PaginationRequestDto pagination, HomeEventsFilterDto? filter = null);

        // Methods for managing sold tickets count
        Task<ApiResponse<bool>> IncrementSoldTicketsCountAsync(Guid eventId, int incrementAmount = 1);
        Task<ApiResponse<bool>> DecrementSoldTicketsCountAsync(Guid eventId, int decrementAmount = 1);
        Task<ApiResponse<(bool CanDelete, string? ErrorMessage)>> CanDeleteEventAsync(Guid eventId);
        Task<ApiResponse<PaginatedResponseDto<CommentResponseDto>>> GetCommentsByPaginateAsync(PaginationRequestDto pagination);
        Task<ApiResponse<PaginatedResponseDto<CommentResponseDto>>> GetCommentsWithFilterAsync(CommentFilterDto filter);
        Task<ApiResponse<PaginatedResponseDto<CommentResponseDto>>> GetCommentsByEventPaginateAsync(Guid eventId, PaginationRequestDto pagination);
        Task<ApiResponse<CollaboratorStaticDto>> GetCollaboratorStaticAsync(string userId);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetCompletedEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null);
        Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetCompletedEventsByUserAsync(string userId, PaginationRequestDto pagination);
        
        // NEW: Global search method for both Event and News
        Task<ApiResponse<List<SearchResultDto>>> GlobalSearchAsync(string searchTerm);
    }
} 