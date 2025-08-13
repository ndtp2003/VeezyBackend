using Data.Mongo.Entities;
using EventService.Application.DTOs.Responses;
using EventService.Application.DTOs.Requests;
using EventService.Application.Common;
using EventService.Domain.Models;

namespace EventService.Application.Interfaces
{
    public interface IEventRepository
    {
        Task<bool> CheckUserExist(string userId);
        Task<User> GetUserByAccountIdAsync(string userId);
        Task<bool> DeleteEventManagerAsync(string id);
        Task<bool> DeleteEventCollaboratorAsync(string id);
        Task<(bool Success, string? ErrorMessage)> DeleteEventAsync(Guid eventId);
        Task<bool> CheckEventManagerExistInEvent(string eventId, string accountId);
        Task<bool> CheckEventCollaboratorExistInEvent(string eventId, string accountId);
        Task<string?> GetUserNameByIdAsync(string userId);
        Task<Event> CreateEventAsync(Event @event);
        Task<EventManager> CreateEventManagerAsync(EventManager em);
        //Task<EventManager?> GetEventManagerByIdAsync(string emId);
        Task<EventManager?> GetEventManagerByEventAndAccountAsync(string eventId, string accountId);
        Task<EventCollaborator> CreateEventCollaboratorAsync(EventCollaborator ec);
        Task<Attendance> CreateAttendanceAsync(Attendance attendance);
        Task<Attendance?> GetAttendanceAsync(string eventId, string accountId);
        Task<Event?> GetEventByIdAsync(Guid eventId);
        Task<Account?> GetAccountByAccountId(string accountId);
        Task<Category?> GetCategoryByIdAsync(Guid categoryId);
        Task<List<Event>> GetEventsByCreatorAsync(string creatorId);
        Task<List<Event>> GetEventsByCreatorApprovedAsync(string creatorId);
        Task<List<Event>> GetPendingEventsAsync(EventStatusFilterDto? filter = null);
        Task<Event> UpdateEventAsync(Event @event);
        Task<List<Event>> GetApprovedEventsAsync(EventStatusFilterDto? filter = null);
        Task<List<Event>> GetRejectedEventsAsync(EventStatusFilterDto? filter = null);
        Task<List<Event>> GetEventsByCategoryAsync(string categoryId);
        Task<List<Event>> SearchEventsAsync(EventSearchCriteria criteria);
        
        // New methods
        Task<List<Event>> GetAllEventsAsync();
        Task<List<Event>> GetCanceledEventsAsync(EventStatusFilterDto? filter = null);
        Task<List<Event>> GetEventsByAccountIdAsync(string accountId);

        Task<List<Event>> GetEventsByEventManagerAsync(string accountId);
        Task<List<EventCollaboratorResponseDto>> GetEventCollaboratorsByEventIdAsync(string eventId);
        Task<List<EventManagerResponseDto>> GetEventManagersByEventIdAsync(string eventId);

        // NEW: Get events assigned to collaborator
        Task<List<Event>> GetEventsByCollaboratorAsync(string collaboratorAccountId);

        // New methods for EventCollaborator with List<string> EventId support
        Task<EventCollaborator?> GetEventCollaboratorByAccountIdAsync(string accountId);
        Task<EventCollaborator> UpdateEventCollaboratorAsync(EventCollaborator eventCollaborator);

        // New methods for collaborator management
        Task<PaginatedResponseDto<UserResponseDto>> GetCollaboratorsByEventManagerAsync(string eventManagerId, int page, int pageSize);
        Task<EventCollaboratorResponseDto?> GetEventCollaboratorByECIdAsync(string ecId);
        Task<bool> RemoveCollaboratorFromEventAsync(string eventId, string collaboratorAccountId);
        Task<bool> DeleteAttendanceAsync(string eventId, string accountId);
        Task<bool> DeleteAllAttendanceByAccountIdAsync(string accountId);

        // Additional methods for reports
        Task<EventManager?> GetEventManagerByIdAsync(string eventManagerId);
        Task<Comment?> GetCommentByIdAsync(Guid commentId);

        // Comment methods
        Task<List<Comment>> GetCommentsByEventIdAsync(string eventId);
        Task<Comment> CreateCommentAsync(Comment comment);
        Task<Comment> UpdateCommentAsync(Guid commentId, string content);
        Task<bool> DeleteCommentAsync(Guid commentId);

        // Report methods
        Task<Report> CreateReportAsync(Report report);
        Task<Report?> GetReportByIdAsync(Guid reportId);
        Task<List<Report>> GetReportsByTargetIdAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType);
        Task<List<Report>> GetReportsByReporterIdAsync(string reporterId);
        Task<List<Report>> GetAllReportsAsync();
        Task<Report> UpdateReportStatusAsync(Guid reportId, Data.Mongo.Entities.ReportStatus status);

        Task<List<Comment>> GetCommentsByUserIdAsync(string userId);
        Task<List<Comment>> GetAllCommentsAsync();
        Task<PaginatedResponseDto<Comment>> GetCommentsWithFilterAsync(CommentFilterModel filter);

        // Xóa report liên quan đến comment hoặc news
        Task DeleteReportsByTargetIdAndTypeAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType);

        Task<long> DeleteCommentsByEventIdAsync(string eventId);
        
        // Hide/Show event methods
        Task<Event> HideEventAsync(Guid eventId);
        Task<Event> ShowEventAsync(Guid eventId);

        Task<List<Event>> GetHomeEventsAsync(HomeEventsFilterDto? filter = null);

        // Methods for managing sold tickets count
        Task<bool> IncrementSoldTicketsCountAsync(Guid eventId, int incrementAmount = 1);
        Task<bool> DecrementSoldTicketsCountAsync(Guid eventId, int decrementAmount = 1);
        Task<(bool CanDelete, string? ErrorMessage)> CanDeleteEventAsync(Guid eventId);
        Task<List<Event>> GetCompletedEventsAsync(EventStatusFilterDto? filter = null);
        Task<List<Event>> GetCompletedEventsByUserAsync(string userId);
        Task<bool> IsEnableWithdrawal(Guid eventId);
        
        // NEW: Global search methods
        Task<List<Event>> SearchEventsByKeywordAsync(string searchTerm);
        Task<List<News>> SearchNewsByKeywordAsync(string searchTerm);
        Task<string?>GetEventNameByIdAsync(string eventId);
        Task<Account?>GetAccountByUserId(string userId);
    }
} 