using Data.Mongo.Entities;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using EventService.Application.Mappings;
using EventService.Domain.Models;
using SharedPref.Utils;
using MongoDB.Driver;
using SharedPref.Enums;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Interfaces;
using Data.Mongo;
using System.Net.Http;
using System.Net.Http.Json;
using EventService.Application.DTOs.Requests;
using Microsoft.Extensions.Configuration;

namespace EventService.Infrastructure.Services
{
    public class EventService : IEventService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IStorageService _storageService;
        private readonly ILogger<EventService> _logger;
        private readonly INotificationService _notificationService;
        private readonly IFundRepository _fundRepository;
        private readonly IEmailService _emailService;
        private readonly MongoDbContext _mongoContext;
        private readonly INewsService _newsService;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public EventService(
            IEventRepository eventRepository,
            IStorageService storageService,
            ILogger<EventService> logger,
            INotificationService notificationService,
            IFundRepository fundRepository,
            IEmailService emailService,
            MongoDbContext mongoContext,
            INewsService newsService,
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _eventRepository = eventRepository;
            _storageService = storageService;
            _logger = logger;
            _notificationService = notificationService;
            _fundRepository = fundRepository;
            _emailService = emailService;
            _mongoContext = mongoContext;
            _newsService = newsService;
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<ApiResponse<EventResponseDto>> CreateEventAsync(CreateEventDto createEventDto, string createdBy)
        {
            try
            {
                var creater = await _eventRepository.GetUserNameByIdAsync(createdBy);

                if (createEventDto.EndAt <= createEventDto.StartAt)
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "End date must be after start date.");
                }

                if (createEventDto.StartAt <= DateTime.UtcNow)
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "Start date must be in the future.");
                }

                foreach (var categoryId in createEventDto.CategoryIds)
                {
                    if (!Guid.TryParse(categoryId, out Guid categoryGuid))
                    {
                        return ApiResponse<EventResponseDto>.Fail(400, $"Invalid category ID format: {categoryId}");
                    }

                    var category = await _eventRepository.GetCategoryByIdAsync(categoryGuid);
                    if (category == null)
                    {
                        return ApiResponse<EventResponseDto>.Fail(404, $"Category with ID {categoryId} not found.");
                    }
                }

                // Create event entity
                var @event = new Event
                {
                    EventId = Guid.NewGuid(),
                    EventName = createEventDto.EventName,
                    EventDescription = createEventDto.EventDescription,
                    EventCoverImageUrl = createEventDto.EventCoverImageUrl,
                    EventLocation = createEventDto.EventLocation,
                    StartAt = createEventDto.StartAt,
                    EndAt = createEventDto.EndAt,
                    Tags = createEventDto.Tags.Select(t => t.ToLower()).ToList(),
                    CategoryIds = createEventDto.CategoryIds,
                    Contents = createEventDto.Contents.Select(c => new EventContent
                    {
                        Position = c.Position,
                        Description = c.Description,
                        ImageUrl = c.ImageUrl
                    }).ToList(),
                    IsApproved = EventTime.Pending,
                    IsActive = true,
                    IsCancelled = false,
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow,
                    BankAccount = createEventDto.BankAccount,
                    BankAccountName = createEventDto.BankAccountName,
                    BankName = createEventDto.BankName
                };

                if (!@event.ValidateContents())
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "Invalid event contents. Maximum 5 sections allowed and positions must be unique between 1-5.");
                }

                var result = await _eventRepository.CreateEventAsync(@event);

                if (result == null)
                {
                    return ApiResponse<EventResponseDto>.Fail(500, "Failed to create event in database.");
                }

                try
                {
                    var notificationResult = await _notificationService.SendAdminNewEventNotificationAsync(
                        result.EventName,
                        result.EventId,
                        creater ?? "Unknown Creator"
                    );

                    if (!notificationResult.Flag)
                    {
                        _logger.LogWarning("Failed to send notification to admin. Error: {Error}",
                            notificationResult.Message);
                        // Don't return error here as the event was created successfully
                    }
                    else
                    {
                        _logger.LogInformation("Successfully sent notification to admin");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending notification to admin");
                    // Don't return error here as the event was created successfully
                }

                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<EventResponseDto>.Fail(500, $"An error occurred while creating the event: {ex.Message}");
            }
        }

        public async Task<ApiResponse<EventResponseDto>> GetEventByIdAsync(Guid eventId)
        {
            try
            {
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                    return ApiResponse<EventResponseDto>.Fail(404, $"Event with ID {eventId} not found.");

                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(@event));
            }
            catch (Exception ex)
            {
                return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while retrieving the event.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByCreatorAsync(string creatorId, PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetEventsByCreatorAsync(creatorId);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving events by creator.");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByCreatorApprovedAsync(string creatorId, PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetEventsByCreatorApprovedAsync(creatorId);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving events by creator.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetManagedEventsAsync(string managerId, PaginationRequestDto pagination)
        {
            try
            {
                // Get ALL events this person has access to (created + co-managed)
                var managedEventIds = await _mongoContext.EventManagers
                    .Find(em => em.AccountId == managerId)
                    .Project(em => em.EventId)
                    .ToListAsync();

                // Also include events they created
                var createdEvents = await _eventRepository.GetEventsByCreatorAsync(managerId);
                var createdEventIds = createdEvents.Select(e => e.EventId.ToString()).ToList();

                // Combine both lists and remove duplicates
                var allEventIds = managedEventIds.Concat(createdEventIds).Distinct().ToList();

                var events = new List<Event>();
                foreach (var eventId in allEventIds)
                {
                    var eventGuid = Guid.Parse(eventId);
                    var eventEntity = await _eventRepository.GetEventByIdAsync(eventGuid);
                    if (eventEntity != null)
                    {
                        events.Add(eventEntity);
                    }
                }

                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving managed events.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetPendingEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null)
        {
            try
            {
                var events = await _eventRepository.GetPendingEventsAsync(filter);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving pending events.");
            }
        }

        public async Task<ApiResponse<EventResponseDto>> ApproveEventAsync(Guid eventId, ApproveEventDto approveEventDto, string adminId)
        {
            try
            {
                if (approveEventDto.IsApproved == EventTime.Pending)
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "You must Approved or Rejected this event.");
                }

                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                {
                    return ApiResponse<EventResponseDto>.Fail(404, $"Event with ID {eventId} not found.");
                }

                // Nếu là từ chối thì chỉ cập nhật trạng thái, gửi notification và email, không tạo manager/fund
                if (approveEventDto.IsApproved == EventTime.Rejected)
                {
                    @event.IsApproved = EventTime.Rejected;
                    @event.ApprovedBy = adminId;
                    @event.ApprovedAt = DateTime.UtcNow;
                    @event.RejectionReason = approveEventDto.RejectionReason;
                    var resultReject = await _eventRepository.UpdateEventAsync(@event);
                    if (resultReject == null)
                    {
                        return ApiResponse<EventResponseDto>.Fail(500, "Failed to update event in database.");
                    }
                    // Gửi notification cho người tạo event
                    try
                    {
                        await _notificationService.SendEventApprovalNotificationAsync(
                            @event.CreatedBy,
                            @event.EventName,
                            @event.EventId,
                            false, // isApproved = false
                            approveEventDto.RejectionReason
                        );
                    }
                    catch (Exception) { /* Không fail nếu gửi notification lỗi */ }

                    // Gửi email cho người tạo event (nếu có hàm gửi email)
                    try
                    {
                        if (_emailService != null)
                        {
                            var creator = await _mongoContext.Users.Find(u => u.UserId.ToString() == @event.CreatedBy).FirstOrDefaultAsync();
                            if (creator != null && !string.IsNullOrEmpty(creator.Email))
                            {
                                await _emailService.SendEventNotificationAsync(
                                    @event.EventId.ToString(),
                                    "Event Rejected",
                                    $"Your event '{@event.EventName}' has been rejected. Reason: {approveEventDto.RejectionReason}",
                                    adminId,
                                    new List<string> { creator.Email }
                                );
                            }
                        }
                    }
                    catch (Exception) { /* Không fail nếu gửi email lỗi */ }

                    return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(resultReject));
                }

                if (@event.IsApproved == EventTime.Approved && approveEventDto.IsApproved == EventTime.Approved)
                {
                    return ApiResponse<EventResponseDto>.Fail(403, "Event has already been approved");
                }

                @event.IsApproved = approveEventDto.IsApproved;
                @event.ApprovedBy = adminId;
                @event.ApprovedAt = DateTime.UtcNow;
                @event.RejectionReason = approveEventDto.IsApproved == EventTime.Rejected ? approveEventDto.RejectionReason : null;

                var accountId = await GetAccountIdByUserId(@event.CreatedBy);
                if (string.IsNullOrEmpty(accountId))
                {
                    return ApiResponse<EventResponseDto>.Fail(500, "Failed to get account information for event creator.");
                }

                var em = new EventManager
                {
                    EMId = Guid.NewGuid(),
                    EventId = eventId.ToString(),
                    AccountId = accountId, // Convert userId to accountId
                    Permisson = Permisson.Owner,
                    AddedBy = adminId,
                    AddedAt = DateTime.UtcNow
                };

                var checkEM = await _eventRepository.CheckEventManagerExistInEvent(@event.EventId.ToString(), em.AccountId);
                if (checkEM is true)
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "Event Manager already exists for this event.");
                }

                var eM = await _eventRepository.CreateEventManagerAsync(em);
                if (eM == null)
                {
                    return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while creating event manager.");
                }

                // Create Attendance record for EventManager
                var eventManagerAttendance = new Attendance
                {
                    AttendanceId = Guid.NewGuid(),
                    EventId = eventId.ToString(),
                    AccountId = em.AccountId,
                    Role = Role.EventManager,
                    JoinedAt = DateTime.UtcNow,
                    CheckedInAt = null
                };

                await _eventRepository.CreateAttendanceAsync(eventManagerAttendance);

                var result = await _eventRepository.UpdateEventAsync(@event);
                if (result == null)
                {
                    return ApiResponse<EventResponseDto>.Fail(500, "Failed to update event in database.");
                }

                // Create event fund if event is approved
                if (approveEventDto.IsApproved == EventTime.Approved)
                {
                    try
                    {
                        var eventFund = new EventFund
                        {
                            FundId = Guid.NewGuid(),
                            EventId = eventId,
                            EventManagerId = Guid.Parse(@event.CreatedBy),
                            TotalRevenue = 0,
                            TotalWithdrawn = 0,
                            AvailableBalance = 0,
                            PlatformFeeRate = 0.01m,
                            PlatformFeePaid = 0,
                            FundStatus = FundStatus.Active,
                            IsWithdrawalEnabled = false,
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };
                        await _fundRepository.CreateEventFundAsync(eventFund);
                    }
                    catch (Exception) { /* Không fail nếu tạo fund lỗi */ }
                }

                // Send notification to event manager
                try
                {
                    await _notificationService.SendEventApprovalNotificationAsync(
                        @event.CreatedBy,
                        @event.EventName,
                        @event.EventId,
                        approveEventDto.IsApproved == EventTime.Approved,
                        approveEventDto.RejectionReason
                    );
                }
                catch (Exception) { /* Không fail nếu gửi notification lỗi */ }

                // Gọi AI service để ingest knowledge nếu event được approved
                if (approveEventDto.IsApproved == EventTime.Approved)
                {
                    try
                    {
                        var aiIngestSuccess = await CallAIServiceIngestKnowledgeAsync(eventId.ToString());
                        if (aiIngestSuccess)
                        {
                            _logger.LogInformation("AI knowledge ingestion successful for approved event {EventId}", eventId);
                        }
                        else
                        {
                            _logger.LogWarning("AI knowledge ingestion failed for approved event {EventId}, but event approval continues", eventId);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Exception during AI knowledge ingestion for event {EventId}, but event approval continues", eventId);
                        // Không fail toàn bộ process nếu AI service có lỗi
                    }
                }

                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(result));
            }
            catch (Exception)
            {
                return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while approving the event.");
            }
        }

        public async Task<ApiResponse<bool>> AddEventManagerToEventAsync(Guid eventId, string newEMId, string eventOwner)
        {
            try
            {
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                    return ApiResponse<bool>.Fail(404, $"Event with ID {eventId} not found.");

                if (@event.IsApproved != EventTime.Approved || @event.IsCancelled == true)
                {
                    return ApiResponse<bool>.Fail(403, "Only approved events that are not canceled can add new Event Manager.");
                }

                if (@event.EndAt < DateTime.UtcNow)
                {
                    return ApiResponse<bool>.Fail(403, "Event has already ended. Cannot add new Event Manager.");
                }

                if (@event.CreatedBy != eventOwner)
                {
                    var account = await _eventRepository.GetAccountByAccountId(eventOwner);
                    if (account == null || account.Role != Role.Admin)
                        return ApiResponse<bool>.Fail(403, "Only the event creator or Admin can add new Event Manager.");
                }

                var newEm = await _eventRepository.GetAccountByAccountId(newEMId);
                if (newEm == null)
                    return ApiResponse<bool>.Fail(404, $"Account with ID {newEMId} not found.");
                if (newEm.Role != Role.EventManager && newEm.Role != Role.Admin)
                    return ApiResponse<bool>.Fail(403, "Only accounts with Event Manager or Admin role can be added as Event Manager.");

                // Convert newEMId (which is accountId) to userId for comparison with event creator
                var newEmUser = await GetUserByAccountId(newEMId);
                if (newEmUser == null)
                    return ApiResponse<bool>.Fail(404, "User information not found for the specified account.");

                // ✅ PREVENT: Owner không thể là Manager của chính event mình tạo
                if (@event.CreatedBy == newEmUser.UserId.ToString())
                {
                    return ApiResponse<bool>.Fail(400, "Event owner cannot be added as Event Manager of their own event.");
                }

                var checkEM = await _eventRepository.CheckEventManagerExistInEvent(@event.EventId.ToString(), newEMId);
                if (checkEM is true)
                {
                    return ApiResponse<bool>.Fail(400, "Event Manager already exists for this event.");
                }

                var em = new EventManager
                {
                    EMId = Guid.NewGuid(),
                    EventId = eventId.ToString(),
                    AccountId = newEMId, // Keep as accountId for EventManager table
                    Permisson = Permisson.Manager,
                    AddedBy = eventOwner,
                    AddedAt = DateTime.UtcNow
                };
                var eM = await _eventRepository.CreateEventManagerAsync(em);
                if (eM == null)
                {
                    return ApiResponse<bool>.Fail(500, "An error occurred while adding event manager.");
                }

                // Create Attendance record for EventManager
                var eventManagerAttendance = new Attendance
                {
                    AttendanceId = Guid.NewGuid(),
                    EventId = eventId.ToString(),
                    AccountId = em.AccountId,
                    Role = Role.EventManager,
                    JoinedAt = DateTime.UtcNow,
                    CheckedInAt = null
                };

                await _eventRepository.CreateAttendanceAsync(eventManagerAttendance);

                var notificationResult = await _notificationService.SendAssignedNotificationAsync(
                    em.AccountId,
                    "Event Assignment Notification",
                    "You have been assigned as a Manager for  " + @event.EventName + ". Please check in My Events.",
                    NotificationType.Assigned
                );

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, ex.Message);
            }
        }

        public async Task<ApiResponse<bool>> AddEventCollaboratorToEventAsync(Guid eventId, string newECId, string eventOwner)
        {
            try
            {
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                    return ApiResponse<bool>.Fail(404, $"Event with ID {eventId} not found.");

                if (@event.IsApproved != EventTime.Approved || @event.IsCancelled == true)
                {
                    return ApiResponse<bool>.Fail(403, "Only approved events that are not canceled can add new Collaborator.");
                }

                if (@event.EndAt < DateTime.UtcNow)
                {
                    return ApiResponse<bool>.Fail(403, "Event has already ended. Cannot add new Collaborator.");
                }


                if (@event.CreatedBy != eventOwner)
                {
                    var account = await _eventRepository.GetAccountByAccountId(eventOwner);
                    if (account == null)
                        return ApiResponse<bool>.Fail(404, "Account not found.");

                    // Admin luôn có quyền
                    if (account.Role == Role.Admin)
                    {
                        // Admin có quyền, continue
                    }
                    // Event Manager của event này cũng có quyền
                    else if (account.Role == Role.EventManager)
                    {
                        var isEventManager = await _eventRepository.CheckEventManagerExistInEvent(@event.EventId.ToString(), eventOwner);
                        if (!isEventManager)
                        {
                            return ApiResponse<bool>.Fail(403, "Only the event creator, Event Managers of this event, or Admin can add new Collaborator.");
                        }
                    }
                    else
                    {
                        return ApiResponse<bool>.Fail(403, "Only the event creator, Event Managers of this event, or Admin can add new Collaborator.");
                    }
                }

                // ✅ PREVENT: Owner không thể là Collaborator của chính event mình tạo 
                if (@event.CreatedBy == newECId)
                {
                    return ApiResponse<bool>.Fail(400, "Event owner cannot be added as Collaborator of their own event.");
                }

                // Check if collaborator already exists in this event
                var checkEC = await _eventRepository.CheckEventCollaboratorExistInEvent(@event.EventId.ToString(), newECId);
                if (checkEC is true)
                {
                    return ApiResponse<bool>.Fail(400, "Event Collaborator already exists for this event.");
                }

                var newEc = await _eventRepository.GetAccountByAccountId(newECId);
                if (newEc == null)
                    return ApiResponse<bool>.Fail(404, $"Account with ID {newECId} not found.");
                if (newEc.Role != Role.Collaborator)
                    return ApiResponse<bool>.Fail(403, "Can not add Event Manager, Admin or Customer");

                // Get existing EventCollaborator for this account
                var existingCollaborator = await _eventRepository.GetEventCollaboratorByAccountIdAsync(newECId);

                if (existingCollaborator != null)
                {
                    // Add eventId to existing EventCollaborator if not already present
                    if (!existingCollaborator.EventId.Contains(eventId.ToString()))
                    {
                        existingCollaborator.EventId.Add(eventId.ToString());
                        await _eventRepository.UpdateEventCollaboratorAsync(existingCollaborator);
                    }
                }
                else
                {
                    // Create new EventCollaborator with eventId in list
                    var newEventCollaborator = new EventCollaborator
                    {
                        ECId = Guid.NewGuid(),
                        EventId = new List<string> { eventId.ToString() },
                        AccountId = newECId,
                        AddedBy = eventOwner,
                        AddedAt = DateTime.UtcNow
                    };

                    await _eventRepository.CreateEventCollaboratorAsync(newEventCollaborator);
                }

                // Create Attendance record for tracking
                var attendance = new Attendance
                {
                    AttendanceId = Guid.NewGuid(),
                    EventId = eventId.ToString(),
                    AccountId = newECId,
                    Role = Role.Collaborator,
                    JoinedAt = DateTime.UtcNow,
                    CheckedInAt = null
                };

                await _eventRepository.CreateAttendanceAsync(attendance);

                var notificationResult = await _notificationService.SendAssignedNotificationAsync(
                    newECId,
                    "Event Assignment Notification",
                    "You have been assigned as a Collaborator for  " + @event.EventName + ". Please check in My Events.",
                    NotificationType.Assigned
                );

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, ex.Message);
            }
        }

        public async Task<List<Event>> GetEventsByEventManagerAsync(string accountId)
        {
            try
            {
                var events = await _eventRepository.GetEventsByEventManagerAsync(accountId);
                return events;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving events by event manager.", ex);
            }
        }

        public Task<List<EventCollaboratorResponseDto>> GetEventCollaboratorsByEventIdAsync(string eventId)
        {
            try
            {
                var eventDetail = _eventRepository.GetEventByIdAsync(Guid.Parse(eventId));
                if (eventDetail == null)
                    throw new Exception($"Event with ID {eventId} not found.");
                return _eventRepository.GetEventCollaboratorsByEventIdAsync(eventId);
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving event collaborators by event ID.", ex);
            }
        }

        public Task<List<EventManagerResponseDto>> GetEventManagersByEventIdAsync(string eventId)
        {
            try
            {
                // Validate GUID format before parsing
                if (!Guid.TryParse(eventId, out Guid parsedEventId))
                {
                    throw new ArgumentException($"Invalid eventId format: {eventId}. Expected GUID format.");
                }

                var eventDetail = _eventRepository.GetEventByIdAsync(parsedEventId);
                if (eventDetail == null)
                    throw new Exception($"Event with ID {eventId} not found.");
                return _eventRepository.GetEventManagersByEventIdAsync(eventId);
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving event managers by event ID.", ex);
            }
        }

        public async Task<ApiResponse<bool>> CancelEventAsync(Guid eventId, string userId)
        {
            try
            {
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                    return ApiResponse<bool>.Fail(404, $"Event with ID {eventId} not found.");

                // ✅ Cho phép hủy event bất kể đang ẩn hay không, chỉ kiểm tra xem đã bị hủy chưa
                if (@event.IsCancelled)
                    return ApiResponse<bool>.Fail(400, "Event is already cancelled.");

                if (@event.CreatedBy != userId)
                {
                    var account = await _eventRepository.GetAccountByUserId(userId);
                    if (account == null)
                    {
                        return ApiResponse<bool>.Fail(404, "Account not found for the provided user ID.");
                    }
                    if (account.Role != Role.Admin)
                    {
                        return ApiResponse<bool>.Fail(403, "Only the event creator or Admin can cancel the event.");
                    }
                }
                @event.IsApproved = EventTime.Rejected;
                @event.ApprovedBy = userId;
                @event.RejectionReason = "Cancel Event";
                @event.IsActive = false;
                @event.IsCancelled = true;
                await _eventRepository.UpdateEventAsync(@event);
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while cancelling the event.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetApprovedEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null)
        {
            try
            {
                var events = await _eventRepository.GetApprovedEventsAsync(filter);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving approved events.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetRejectedEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null)
        {
            try
            {
                var events = await _eventRepository.GetRejectedEventsAsync(filter);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving rejected events.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByCategoryAsync(string categoryId, PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetEventsByCategoryAsync(categoryId);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving events by category.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> SearchEventsAsync(EventSearchCriteria criteria, PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.SearchEventsAsync(criteria);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while searching events.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetAllEventsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetAllEventsAsync();
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while searching events.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetCanceledEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null)
        {
            try
            {
                var events = await _eventRepository.GetCanceledEventsAsync(filter);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while searching events.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetEventsByAccountIdAsync(string accountId, PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetEventsByAccountIdAsync(accountId);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while searching events.");
            }
        }

        public async Task<ApiResponse<EventResponseDto>> UpdateEventAsync(Guid eventId, UpdateEventDto updateEventDto, string userId)
        {
            try
            {
                var existingEvent = await _eventRepository.GetEventByIdAsync(eventId);
                if (existingEvent == null)
                {
                    return ApiResponse<EventResponseDto>.Fail(404, $"Event with ID {eventId} not found.");
                }

                // Check if user has permission to update the event
                if (existingEvent.CreatedBy != userId)
                {
                    var account = await _eventRepository.GetAccountByAccountId(userId);
                    if (account == null || account.Role != Role.Admin)
                        return ApiResponse<EventResponseDto>.Fail(403, "Only the event creator or Admin can update the event.");
                }

                // Check if event can be updated (similar to cancel conditions)
                if (!existingEvent.IsActive || existingEvent.IsCancelled)
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "Event is either inactive or already cancelled.");
                }

                if (existingEvent.EndAt <= DateTime.UtcNow)
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "Cannot update an event was end.");
                }

                // Validate event dates
                if (updateEventDto.EndAt <= updateEventDto.StartAt)
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "End time must be after start time.");
                }

                /*if (updateEventDto.StartAt <= DateTime.UtcNow)
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "Start time must be in the future.");
                }*/

                // Update event properties
                existingEvent.EventName = updateEventDto.EventName;
                existingEvent.EventDescription = updateEventDto.EventDescription;
                existingEvent.StartAt = updateEventDto.StartAt;
                existingEvent.EndAt = updateEventDto.EndAt;
                existingEvent.EventLocation = updateEventDto.EventLocation;
                existingEvent.CategoryIds = updateEventDto.CategoryIds;
                existingEvent.Tags = updateEventDto.Tags?.Select(t => t.ToLower()).ToList() ?? existingEvent.Tags;
                existingEvent.BankAccount = updateEventDto.BankAccount;
                existingEvent.BankAccountName = updateEventDto.BankAccountName;
                existingEvent.BankName = updateEventDto.BankName;

                // Handle contents update if provided
                if (updateEventDto.Contents != null)
                {
                    if (!existingEvent.ValidateContents())
                    {
                        return ApiResponse<EventResponseDto>.Fail(400, "Invalid event contents. Maximum 5 sections allowed and positions must be unique between 1-5.");
                    }

                    existingEvent.Contents = updateEventDto.Contents.Select(c => new EventContent
                    {
                        Position = c.Position,
                        Description = c.Description,
                        ImageUrl = c.ImageUrl
                    }).ToList();
                }

                // Handle image update if provided
                if (!string.IsNullOrEmpty(updateEventDto.EventCoverImageUrl) && updateEventDto.EventCoverImageUrl != existingEvent.EventCoverImageUrl)
                {
                    // Delete old image if exists
                    if (!string.IsNullOrEmpty(existingEvent.EventCoverImageUrl))
                    {
                        await _storageService.DeleteImageAsync(existingEvent.EventCoverImageUrl);
                    }
                    existingEvent.EventCoverImageUrl = updateEventDto.EventCoverImageUrl;
                }

                var updatedEvent = await _eventRepository.UpdateEventAsync(existingEvent);
                // Gọi AI service để ingest knowledge nếu event được approved

                try
                {
                    var aiIngestSuccess = await CallAIServiceIngestKnowledgeAsync(eventId.ToString());
                    if (aiIngestSuccess)
                    {
                        _logger.LogInformation("AI knowledge ingestion successful for approved event {EventId}", eventId);
                    }
                    else
                    {
                        _logger.LogWarning("AI knowledge ingestion failed for approved event {EventId}, but event approval continues", eventId);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Exception during AI knowledge ingestion for event {EventId}, but event approval continues", eventId);
                    // Không fail toàn bộ process nếu AI service có lỗi
                }

                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(updatedEvent));
            }
            catch (Exception ex)
            {
                return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while updating the event.");
            }
        }

        // New methods for collaborator management
        public async Task<ApiResponse<PaginatedResponseDto<UserResponseDto>>> GetCollaboratorsByEventManagerAsync(string eventManagerId, int page, int pageSize)
        {
            try
            {
                var collaborators = await _eventRepository.GetCollaboratorsByEventManagerAsync(eventManagerId, page, pageSize);
                return ApiResponse<PaginatedResponseDto<UserResponseDto>>.Success(collaborators);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<UserResponseDto>>.Fail(500, "An error occurred while retrieving collaborators.");
            }
        }

        public async Task<ApiResponse<bool>> RemoveCollaboratorFromEventAsync(Guid eventId, string collaboratorAccountId, string requesterId)
        {
            try
            {
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                    return ApiResponse<bool>.Fail(404, $"Event with ID {eventId} not found.");

                // ✅ PERMISSION: Event creator, Event managers của event này, hoặc Admin
                if (@event.CreatedBy != requesterId)
                {
                    var account = await _eventRepository.GetAccountByAccountId(requesterId);
                    if (account == null)
                        return ApiResponse<bool>.Fail(404, "Account not found.");

                    // Admin luôn có quyền
                    if (account.Role == Role.Admin)
                    {
                        // Admin có quyền, continue
                    }
                    // Event Manager của event này cũng có quyền
                    else if (account.Role == Role.EventManager)
                    {
                        var isEventManager = await _eventRepository.CheckEventManagerExistInEvent(@event.EventId.ToString(), requesterId);
                        if (!isEventManager)
                        {
                            return ApiResponse<bool>.Fail(403, "Only the event creator, Event Managers of this event, or Admin can remove collaborators.");
                        }
                    }
                    else
                    {
                        return ApiResponse<bool>.Fail(403, "Only the event creator, Event Managers of this event, or Admin can remove collaborators.");
                    }
                }

                // Check if collaborator exists in this event
                var collaboratorExists = await _eventRepository.CheckEventCollaboratorExistInEvent(eventId.ToString(), collaboratorAccountId);
                if (!collaboratorExists)
                {
                    return ApiResponse<bool>.Fail(404, "Collaborator not found in this event.");
                }

                // ✅ FIXED: RemoveCollaboratorFromEventAsync đã handle việc xóa Attendance internally
                // Không cần gọi DeleteAttendanceAsync riêng nữa
                var removeResult = await _eventRepository.RemoveCollaboratorFromEventAsync(eventId.ToString(), collaboratorAccountId);
                if (!removeResult)
                {
                    return ApiResponse<bool>.Fail(500, "Failed to remove collaborator from event.");
                }

                var notificationResult = await _notificationService.SendAssignedNotificationAsync(
                    collaboratorAccountId,
                    "Event Assignment Notification",
                    "You have been removed from  " + @event.EventName + ".",
                    NotificationType.RemovedAssigned
                );

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while removing collaborator from event.");
            }
        }

        public async Task<ApiResponse<bool>> RemoveEventManagerFromEventAsync(Guid eventId, string managerAccountId, string requesterId)
        {
            try
            {
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                    return ApiResponse<bool>.Fail(404, $"Event with ID {eventId} not found.");

                // Check permission - only event creator or admin can remove managers
                if (@event.CreatedBy != requesterId)
                {
                    var account = await _eventRepository.GetAccountByAccountId(requesterId);
                    if (account == null || account.Role != Role.Admin)
                        return ApiResponse<bool>.Fail(403, "Only the event creator or Admin can remove Event Manager.");
                }

                // Check if manager exists in this event
                var managerExists = await _eventRepository.CheckEventManagerExistInEvent(eventId.ToString(), managerAccountId);
                if (!managerExists)
                {
                    return ApiResponse<bool>.Fail(404, "Event Manager not found in this event.");
                }

                // ✅ BUSINESS LOGIC: Remove Event Manager from specific event
                // Since EventManager: 1 record = 1 event, removing = deleting the record + attendance

                // Find EventManager record by eventId and accountId
                var targetManager = await _eventRepository.GetEventManagerByEventAndAccountAsync(eventId.ToString(), managerAccountId);

                if (targetManager == null)
                {
                    return ApiResponse<bool>.Fail(404, "Event Manager record not found.");
                }

                // Remove EventManager record (vì 1 record = 1 event)
                var removeResult = await _eventRepository.DeleteEventManagerAsync(targetManager.EMId.ToString());
                if (!removeResult)
                {
                    return ApiResponse<bool>.Fail(500, "Failed to remove Event Manager from event.");
                }

                // Remove corresponding Attendance record
                await _eventRepository.DeleteAttendanceAsync(eventId.ToString(), managerAccountId);

                var notificationResult = await _notificationService.SendAssignedNotificationAsync(
                    managerAccountId,
                    "Event Assignment Notification",
                    "You have been removed from  " + @event.EventName + ".",
                    NotificationType.RemovedAssigned
                );

                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while removing Event Manager from event.");
            }
        }



        public async Task<ApiResponse<EventCollaboratorResponseDto>> GetEventCollaboratorByECIdAsync(string ecId)
        {
            try
            {
                var collaborator = await _eventRepository.GetEventCollaboratorByECIdAsync(ecId);
                if (collaborator == null)
                {
                    return ApiResponse<EventCollaboratorResponseDto>.Fail(404, "Event collaborator not found.");
                }

                return ApiResponse<EventCollaboratorResponseDto>.Success(collaborator);
            }
            catch (Exception ex)
            {
                return ApiResponse<EventCollaboratorResponseDto>.Fail(500, "An error occurred while retrieving collaborator details.");
            }
        }

        private PaginatedResponseDto<EventResponseDto> PaginateEvents(List<Event> events, PaginationRequestDto pagination)
        {
            var totalItems = events.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedItems = events
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .Select(EventMappingProfile.MapToResponseDto)
                .ToList();

            return new PaginatedResponseDto<EventResponseDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                PageSize = pagination.PageSize,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }

        private async Task<PaginatedResponseDto<EventResponseDto>> PaginateEventsWithDetailsAsync(List<Event> events, PaginationRequestDto pagination)
        {
            var totalItems = events.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedEvents = events
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .ToList();

            var paginatedItems = new List<EventResponseDto>();
            foreach (var @event in paginatedEvents)
            {
                var eventDto = await EventMappingProfile.MapToResponseDtoWithDetailsAsync(@event, _eventRepository);
                paginatedItems.Add(eventDto);
            }

            return new PaginatedResponseDto<EventResponseDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }
        private PaginatedResponseDto<CommentResponseDto> PaginateComments(List<CommentResponseDto> comments, PaginationRequestDto pagination)
        {
            var totalItems = comments.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedItems = comments
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .ToList();

            return new PaginatedResponseDto<CommentResponseDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }

        private async Task<PaginatedResponseDto<CommentResponseDto>> PaginateCommentsWithDetailsAsync(List<Comment> comments, PaginationRequestDto pagination)
        {
            var totalItems = comments.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;

            var paginatedComments = comments
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .ToList();

            var paginatedItems = new List<CommentResponseDto>();
            foreach (var comment in paginatedComments)
            {
                var commentDto = await MapToCommentResponseDtoWithDetailsAsync(comment);
                paginatedItems.Add(commentDto);
            }

            return new PaginatedResponseDto<CommentResponseDto>
            {
                Items = paginatedItems,
                TotalItems = totalItems,
                TotalPages = totalPages,
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
        }

        //  NEW: Send notification to event participants
        public async Task<ApiResponse<SendNotificationResponseDto>> SendEventNotificationAsync(Guid eventId, SendNotificationDto notificationDto, string senderId)
        {
            try
            {
                // 1. Validate event exists and sender has permission
                var eventExists = await _eventRepository.GetEventByIdAsync(eventId);
                if (eventExists == null)
                {
                    return ApiResponse<SendNotificationResponseDto>.Fail(404, "Event not found");
                }

                // Check if sender is Event Owner, Event Manager, or Admin
                var isEventOwner = eventExists.CreatedBy == senderId;
                var managers = await _eventRepository.GetEventManagersByEventIdAsync(eventId.ToString());
                var isEventManager = managers.Any(em => em.AccountId == senderId);
                var isAdmin = true; // Assume admin check will be handled by authorization

                if (!isEventOwner && !isEventManager && !isAdmin)
                {
                    return ApiResponse<SendNotificationResponseDto>.Fail(403, "You don't have permission to send notifications for this event");
                }

                // 2. Get participant emails based on recipient type
                var recipientEmails = new List<string>();

                switch (notificationDto.RecipientType.ToLower())
                {
                    case "all":
                        recipientEmails.AddRange(await GetAllParticipantEmails(eventId.ToString()));
                        break;
                    case "customers":
                        recipientEmails.AddRange(await GetCustomerEmails(eventId.ToString()));
                        break;
                    case "managers":
                        recipientEmails.AddRange(await GetManagerEmails(eventId.ToString()));
                        break;
                    case "collaborators":
                        recipientEmails.AddRange(await GetCollaboratorEmails(eventId.ToString()));
                        break;
                    default:
                        return ApiResponse<SendNotificationResponseDto>.Fail(400, "Invalid recipient type");
                }

                if (!recipientEmails.Any())
                {
                    return ApiResponse<SendNotificationResponseDto>.Fail(400, "No recipients found for the specified type");
                }

                // 3. Send notification email
                var success = await _emailService.SendEventNotificationAsync(
                    eventId.ToString(),
                    notificationDto.Subject,
                    notificationDto.Content,
                    senderId,
                    recipientEmails
                );

                if (!success)
                {
                    return ApiResponse<SendNotificationResponseDto>.Fail(500, "Failed to send notifications");
                }

                // 4. Return response
                var response = new SendNotificationResponseDto
                {
                    BatchId = Guid.NewGuid().ToString(),
                    TotalSent = recipientEmails.Count,
                    Failed = 0,
                    SentAt = DateTime.UtcNow,
                    Message = $"Successfully sent notifications to {recipientEmails.Count} recipients"
                };

                return ApiResponse<SendNotificationResponseDto>.Success(response);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in SendEventNotificationAsync: {ex.Message}");
                return ApiResponse<SendNotificationResponseDto>.Fail(500, "An error occurred while sending notifications");
            }
        }

        // ✅ NEW: Get email history for event
        public async Task<ApiResponse<List<EmailLogDto>>> GetEventEmailHistoryAsync(Guid eventId, PaginationRequestDto pagination)
        {
            try
            {
                var emailHistory = await _emailService.GetEmailHistoryByEventAsync(eventId.ToString(), pagination.Page, pagination.PageSize);
                return ApiResponse<List<EmailLogDto>>.Success(emailHistory);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in GetEventEmailHistoryAsync: {ex.Message}");
                return ApiResponse<List<EmailLogDto>>.Fail(500, "An error occurred while getting email history");
            }
        }

        // Helper methods to get participant emails
        private async Task<List<string>> GetAllParticipantEmails(string eventId)
        {
            var emails = new List<string>();
            emails.AddRange(await GetCustomerEmails(eventId));
            emails.AddRange(await GetManagerEmails(eventId));
            emails.AddRange(await GetCollaboratorEmails(eventId));
            return emails.Distinct().ToList();
        }

        private async Task<List<string>> GetCustomerEmails(string eventId)
        {
            try
            {
                // Get customers from Attendance with Role = Customer
                var customerAttendances = await _mongoContext.Attendances
                    .Find(a => a.EventId == eventId && a.Role == Role.Customer)
                    .ToListAsync();

                var emails = new List<string>();
                foreach (var attendance in customerAttendances)
                {
                    var account = await _eventRepository.GetAccountByAccountId(attendance.AccountId);
                    if (account != null && !string.IsNullOrEmpty(account.Email))
                    {
                        emails.Add(account.Email);
                    }
                }
                return emails;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting customer emails: {ex.Message}");
                return new List<string>();
            }
        }

        private async Task<List<string>> GetManagerEmails(string eventId)
        {
            try
            {
                // Get managers from Attendance with Role = EventManager + Event Owner
                var managerAttendances = await _mongoContext.Attendances
                    .Find(a => a.EventId == eventId && a.Role == Role.EventManager)
                    .ToListAsync();

                var emails = new List<string>();
                foreach (var attendance in managerAttendances)
                {
                    var account = await _eventRepository.GetAccountByAccountId(attendance.AccountId);
                    if (account != null && !string.IsNullOrEmpty(account.Email))
                    {
                        emails.Add(account.Email);
                    }
                }

                // Also add Event Owner email
                var eventEntity = await _eventRepository.GetEventByIdAsync(Guid.Parse(eventId));
                if (eventEntity != null)
                {
                    var ownerAccount = await _eventRepository.GetAccountByAccountId(eventEntity.CreatedBy);
                    if (ownerAccount != null && !string.IsNullOrEmpty(ownerAccount.Email))
                    {
                        emails.Add(ownerAccount.Email);
                    }
                }

                return emails.Distinct().ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting manager emails: {ex.Message}");
                return new List<string>();
            }
        }

        private async Task<List<string>> GetCollaboratorEmails(string eventId)
        {
            try
            {
                // Get collaborators from Attendance with Role = Collaborator
                var collaboratorAttendances = await _mongoContext.Attendances
                    .Find(a => a.EventId == eventId && a.Role == Role.Collaborator)
                    .ToListAsync();

                var emails = new List<string>();
                foreach (var attendance in collaboratorAttendances)
                {
                    var account = await _eventRepository.GetAccountByAccountId(attendance.AccountId);
                    if (account != null && !string.IsNullOrEmpty(account.Email))
                    {
                        emails.Add(account.Email);
                    }
                }
                return emails;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting collaborator emails: {ex.Message}");
                return new List<string>();
            }
        }
        // Report methods
        public async Task<ApiResponse<ReportResponseDto>> ReportEventAsync(Guid eventId, ReportEventDto reportDto, string reporterId)
        {
            try
            {
                var eventDetail = await _eventRepository.GetEventByIdAsync(eventId);
                if (eventDetail == null)
                    return ApiResponse<ReportResponseDto>.Fail(404, $"Event with ID {eventId} not found.");

                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = eventId.ToString(),
                    TargetType = Data.Mongo.Entities.ReportTargetType.Event,
                    ReporterId = reporterId,
                    Reason = reportDto.Reason,
                    Description = reportDto.Description,
                    Status = Data.Mongo.Entities.ReportStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _eventRepository.CreateReportAsync(report);

                // Send notification to admin
                try
                {
                    _logger.LogInformation("[ReportEventAsync] Sending notification to admin about new report");
                    var payload = new
                    {
                        reporterId = reporterId,
                        reportType = "Event",
                        targetId = eventId,
                        reason = reportDto.Reason
                    };
                    var response = await _httpClient.PostAsJsonAsync("/api/notifications/admin-report", payload);
                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogWarning($"[ReportEventAsync] Failed to send notification to admin. StatusCode: {response.StatusCode}");
                    }
                    else
                    {
                        _logger.LogInformation("[ReportEventAsync] Successfully sent notification to admin");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[ReportEventAsync] Error sending notification to admin");
                }

                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> ReportEventManagerAsync(string eventManagerId, ReportEventManagerDto reportDto, string reporterId)
        {
            try
            {
                var eventManager = await _eventRepository.GetEventManagerByIdAsync(eventManagerId);
                if (eventManager == null)
                    return ApiResponse<ReportResponseDto>.Fail(404, $"Event Manager with ID {eventManagerId} not found.");

                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = eventManagerId,
                    TargetType = Data.Mongo.Entities.ReportTargetType.EventManager,
                    ReporterId = reporterId,
                    Reason = reportDto.Reason,
                    Description = reportDto.Description,
                    Status = Data.Mongo.Entities.ReportStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _eventRepository.CreateReportAsync(report);

                // Send notification to admin
                try
                {
                    _logger.LogInformation("[ReportEventManagerAsync] Sending notification to admin about new report");
                    var payload = new
                    {
                        reporterId = reporterId,
                        reportType = "EventManager",
                        targetId = eventManagerId,
                        reason = reportDto.Reason
                    };
                    var response = await _httpClient.PostAsJsonAsync("/api/notifications/admin-report", payload);
                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogWarning($"[ReportEventManagerAsync] Failed to send notification to admin. StatusCode: {response.StatusCode}");
                    }
                    else
                    {
                        _logger.LogInformation("[ReportEventManagerAsync] Successfully sent notification to admin");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[ReportEventManagerAsync] Error sending notification to admin");
                }

                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> ReportCommentAsync(Guid commentId, ReportCommentDto reportDto, string reporterId)
        {
            try
            {
                var comment = await _eventRepository.GetCommentByIdAsync(commentId);
                if (comment == null)
                    return ApiResponse<ReportResponseDto>.Fail(404, $"Comment with ID {commentId} not found.");

                var report = new Report
                {
                    ReportId = Guid.NewGuid(),
                    TargetId = commentId.ToString(),
                    TargetType = Data.Mongo.Entities.ReportTargetType.Comment,
                    ReporterId = reporterId,
                    Reason = reportDto.Reason,
                    Description = reportDto.Description,
                    Status = Data.Mongo.Entities.ReportStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _eventRepository.CreateReportAsync(report);

                // Send notification to admin
                try
                {
                    _logger.LogInformation("[ReportCommentAsync] Sending notification to admin about new report");
                    var payload = new
                    {
                        reporterId = reporterId,
                        reportType = "Comment",
                        targetId = commentId,
                        reason = reportDto.Reason
                    };
                    var response = await _httpClient.PostAsJsonAsync("/api/notifications/admin-report", payload);
                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogWarning($"[ReportCommentAsync] Failed to send notification to admin. StatusCode: {response.StatusCode}");
                    }
                    else
                    {
                        _logger.LogInformation("[ReportCommentAsync] Successfully sent notification to admin");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[ReportCommentAsync] Error sending notification to admin");
                    // Don't return error here as the report was created successfully
                }

                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while creating the report.");
            }
        }

        public async Task<ApiResponse<List<ReportResponseDto>>> GetReportsByTargetIdAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType)
        {
            try
            {
                var reports = await _eventRepository.GetReportsByTargetIdAsync(targetId, targetType);
                return ApiResponse<List<ReportResponseDto>>.Success(reports.Select(MapToReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<List<ReportResponseDto>>> GetReportsByReporterIdAsync(string reporterId)
        {
            try
            {
                var reports = await _eventRepository.GetReportsByReporterIdAsync(reporterId);
                return ApiResponse<List<ReportResponseDto>>.Success(reports.Select(MapToReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<List<ReportResponseDto>>> GetAllReportsAsync()
        {
            try
            {
                var reports = await _eventRepository.GetAllReportsAsync();
                return ApiResponse<List<ReportResponseDto>>.Success(reports.Select(MapToReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports.");
            }
        }

        public async Task<ApiResponse<ReportResponseDto>> UpdateReportStatusAsync(Guid reportId, Data.Mongo.Entities.ReportStatus status)
        {
            try
            {
                var report = await _eventRepository.UpdateReportStatusAsync(reportId, status);
                return ApiResponse<ReportResponseDto>.Success(MapToReportResponseDto(report));
            }
            catch (Exception ex)
            {
                return ApiResponse<ReportResponseDto>.Fail(500, "An error occurred while updating report status.");
            }
        }

        private ReportResponseDto MapToReportResponseDto(Report report)
        {
            return new ReportResponseDto
            {
                ReportId = report.ReportId,
                TargetId = report.TargetId,
                TargetType = report.TargetType,
                ReporterId = report.ReporterId,
                Reason = report.Reason,
                Description = report.Description,
                Status = report.Status,
                CreatedAt = report.GetCreatedAtInVietnamTime(),
                UpdatedAt = report.GetUpdatedAtInVietnamTime()
            };
        }

        // Comment methods implementation
        public async Task<ApiResponse<CommentResponseDto>> CreateCommentAsync(CreateCommentDto createCommentDto, string accountId)
        {
            try
            {
                // Convert accountId to userId
                var user = await GetUserByAccountId(accountId);
                if (user == null)
                {
                    return ApiResponse<CommentResponseDto>.Fail(404, "User not found");
                }

                var comment = new Comment
                {
                    CommentId = Guid.NewGuid(),
                    EventId = createCommentDto.EventId,
                    UserId = user.UserId.ToString(), // Use userId instead of accountId
                    Content = createCommentDto.Content,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _eventRepository.CreateCommentAsync(comment);
                // Trả về kèm avatarUrl và fullName
                var response = MapToCommentResponseDto(result);
                response.AvatarUrl = user.AvatarUrl;
                response.FullName = user.FullName;
                return ApiResponse<CommentResponseDto>.Success(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<CommentResponseDto>.Fail(500, "An error occurred while creating the comment.");
            }
        }

        public async Task<ApiResponse<CommentResponseDto>> UpdateCommentAsync(Guid commentId, UpdateCommentDto updateCommentDto, string accountId, bool isAdmin)
        {
            try
            {
                var comment = await _eventRepository.GetCommentByIdAsync(commentId);
                if (comment == null)
                    return ApiResponse<CommentResponseDto>.Fail(404, "Comment not found.");

                if (!isAdmin)
                {
                    // Convert accountId to userId for comparison
                    var user = await GetUserByAccountId(accountId);
                    if (user == null)
                        return ApiResponse<CommentResponseDto>.Fail(404, "User not found");

                    if (comment.UserId != user.UserId.ToString())
                        return ApiResponse<CommentResponseDto>.Fail(403, "You are not authorized to update this comment.");
                }

                comment.Content = updateCommentDto.Content;
                comment.UpdatedAt = DateTime.UtcNow;

                var result = await _eventRepository.UpdateCommentAsync(comment.CommentId, comment.Content);
                return ApiResponse<CommentResponseDto>.Success(MapToCommentResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<CommentResponseDto>.Fail(500, "An error occurred while updating the comment.");
            }
        }

        public async Task<ApiResponse<bool>> DeleteCommentAsync(Guid commentId, string accountId, bool isAdmin)
        {
            var comment = await _eventRepository.GetCommentByIdAsync(commentId);
            if (comment == null)
                return ApiResponse<bool>.Fail(404, "Comment not found");

            if (!isAdmin)
            {
                // Convert accountId to userId for comparison
                var user = await GetUserByAccountId(accountId);
                if (user == null)
                    return ApiResponse<bool>.Fail(404, "User not found");

                if (comment.UserId != user.UserId.ToString())
                    return ApiResponse<bool>.Fail(403, "You are not allowed to delete this comment");
            }

            var deleted = await _eventRepository.DeleteCommentAsync(commentId);
            if (!deleted)
                return ApiResponse<bool>.Fail(500, "Failed to delete comment");
            return ApiResponse<bool>.Success(true);
        }

        public async Task<ApiResponse<List<CommentResponseDto>>> GetCommentsByEventIdAsync(string eventId)
        {
            try
            {
                var comments = await _eventRepository.GetCommentsByEventIdAsync(eventId);
                var commentDtos = new List<CommentResponseDto>();
                foreach (var comment in comments)
                {
                    var dto = MapToCommentResponseDto(comment);
                    var user = await _mongoContext.Users.Find(u => u.UserId.ToString() == comment.UserId).FirstOrDefaultAsync();
                    dto.AvatarUrl = user?.AvatarUrl;
                    dto.FullName = user?.FullName;
                    commentDtos.Add(dto);
                }
                return ApiResponse<List<CommentResponseDto>>.Success(commentDtos);
            }
            catch (Exception ex)
            {
                return ApiResponse<List<CommentResponseDto>>.Fail(500, "An error occurred while retrieving comments.");
            }
        }

        public async Task<ApiResponse<CommentResponseDto>> GetCommentByIdAsync(Guid commentId)
        {
            try
            {
                var comment = await _eventRepository.GetCommentByIdAsync(commentId);
                if (comment == null)
                    return ApiResponse<CommentResponseDto>.Fail(404, "Comment not found.");
                var dto = MapToCommentResponseDto(comment);
                var user = await _mongoContext.Users.Find(u => u.UserId.ToString() == comment.UserId).FirstOrDefaultAsync();
                dto.AvatarUrl = user?.AvatarUrl;
                dto.FullName = user?.FullName;
                return ApiResponse<CommentResponseDto>.Success(dto);
            }
            catch (Exception ex)
            {
                return ApiResponse<CommentResponseDto>.Fail(500, "An error occurred while retrieving the comment.");
            }
        }

        private CommentResponseDto MapToCommentResponseDto(Comment comment)
        {
            return new CommentResponseDto
            {
                CommentId = comment.CommentId,
                EventId = comment.EventId,
                UserId = comment.UserId,
                Content = comment.Content,
                CreatedAt = comment.GetCreatedAtInVietnamTime(),
                UpdatedAt = comment.GetUpdatedAtInVietnamTime()
            };
        }

        private async Task<CommentResponseDto> MapToCommentResponseDtoWithDetailsAsync(Comment comment)
        {
            var baseDto = MapToCommentResponseDto(comment);
            
            // Populate EventName
            if (!string.IsNullOrEmpty(comment.EventId))
            {
                var eventEntity = await _eventRepository.GetEventByIdAsync(Guid.Parse(comment.EventId));
                if (eventEntity != null)
                {
                    baseDto.EventName = eventEntity.EventName;
                }
            }

            // Populate user details
            var user = await _mongoContext.Users.Find(u => u.UserId.ToString() == comment.UserId).FirstOrDefaultAsync();
            if (user != null)
            {
                baseDto.AvatarUrl = user.AvatarUrl;
                baseDto.FullName = user.FullName;
            }

            return baseDto;
        }

        // NEW: Get events assigned to collaborator
        public async Task<ApiResponse<List<EventResponseDto>>> GetEventsByCollaboratorAsync(string collaboratorAccountId)
        {
            try
            {
                var events = await _eventRepository.GetEventsByCollaboratorAsync(collaboratorAccountId);
                var eventResponseDtos = events.Select(EventMappingProfile.MapToResponseDto).ToList();
                return ApiResponse<List<EventResponseDto>>.Success(eventResponseDtos);
            }
            catch (Exception ex)
            {
                return ApiResponse<List<EventResponseDto>>.Fail(500, "An error occurred while retrieving events assigned to collaborator.");
            }
        }
        public async Task<ApiResponse<List<CommentResponseDto>>> GetCommentsByUserIdAsync(string userId)
        {
            try
            {
                var comments = await _eventRepository.GetCommentsByUserIdAsync(userId);
                var commentDtos = new List<CommentResponseDto>();
                var user = await _mongoContext.Users.Find(u => u.UserId.ToString() == userId).FirstOrDefaultAsync();
                foreach (var comment in comments)
                {
                    var dto = MapToCommentResponseDto(comment);
                    dto.AvatarUrl = user?.AvatarUrl;
                    dto.FullName = user?.FullName;
                    commentDtos.Add(dto);
                }
                return ApiResponse<List<CommentResponseDto>>.Success(commentDtos);
            }
            catch (Exception ex)
            {
                return ApiResponse<List<CommentResponseDto>>.Fail(500, "An error occurred while retrieving comments by user.");
            }
        }

        public async Task<ApiResponse<List<CommentResponseDto>>> GetAllCommentsAsync()
        {
            try
            {
                var comments = await _eventRepository.GetAllCommentsAsync();
                var commentDtos = new List<CommentResponseDto>();
                foreach (var comment in comments)
                {
                    var dto = MapToCommentResponseDto(comment);
                    var user = await _mongoContext.Users.Find(u => u.UserId.ToString() == comment.UserId).FirstOrDefaultAsync();
                    dto.AvatarUrl = user?.AvatarUrl;
                    dto.FullName = user?.FullName;
                    commentDtos.Add(dto);
                }
                return ApiResponse<List<CommentResponseDto>>.Success(commentDtos);
            }
            catch (Exception ex)
            {
                return ApiResponse<List<CommentResponseDto>>.Fail(500, "An error occurred while retrieving all comments.");
            }
        }

        public async Task<ApiResponse<List<ReportResponseDto>>> GetReportsByStatusAsync(string status)
        {
            try
            {
                var allReports = await _eventRepository.GetAllReportsAsync();
                var filtered = allReports.Where(r => r.Status.ToString().Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();
                return ApiResponse<List<ReportResponseDto>>.Success(filtered.Select(MapToReportResponseDto).ToList());
            }
            catch (Exception ex)
            {
                return ApiResponse<List<ReportResponseDto>>.Fail(500, "An error occurred while retrieving reports by status.");
            }
        }

        public async Task DeleteReportsByTargetIdAndTypeAsync(string targetId, Data.Mongo.Entities.ReportTargetType targetType)
        {
            var filter = Builders<Report>.Filter.And(
                Builders<Report>.Filter.Eq(r => r.TargetId, targetId),
                Builders<Report>.Filter.Eq(r => r.TargetType, targetType)
            );
            await _mongoContext.Reports.DeleteManyAsync(filter);
        }

        public async Task<ApiResponse<bool>> DeleteEventWithDependenciesAsync(Guid eventId, string userId, bool isAdmin)
        {
            // 1. Lấy event
            var eventEntity = await _eventRepository.GetEventByIdAsync(eventId);
            if (eventEntity == null)
                return ApiResponse<bool>.Fail(404, "Event not found");

            // 2. Kiểm tra quyền
            if (!isAdmin && eventEntity.CreatedBy != userId)
                return ApiResponse<bool>.Fail(403, "You are not allowed to delete this event");

            // 3. Kiểm tra điều kiện xóa event (đã được xử lý trong repository)
            // Logic kiểm tra vé đã bán và thời gian bắt đầu đã được chuyển vào repository

            // 4. Xóa các dữ liệu liên quan
            // Lấy danh sách news và comment trước khi xóa để xóa report và notification
            var newsList = await _newsService.GetNewsByEventAsync(new PaginationRequestDto { Page = 1, PageSize = 1000 }, eventId.ToString());
            var comments = await GetCommentsByEventIdAsync(eventId.ToString());

            // Xóa report và notification liên quan đến news
            if (newsList.Flag && newsList.Data != null)
            {
                foreach (var news in newsList.Data.Items)
                {
                    await _newsService.DeleteReportsByTargetIdAndTypeAsync(news.NewsId.ToString(), Data.Mongo.Entities.ReportTargetType.News);
                    await _notificationService.DeleteNotificationsByRedirectUrlAsync($"/news/{news.NewsId}");
                }
            }

            // Xóa report và notification liên quan đến comment
            if (comments.Flag && comments.Data != null)
            {
                foreach (var comment in comments.Data)
                {
                    await DeleteReportsByTargetIdAndTypeAsync(comment.CommentId.ToString(), Data.Mongo.Entities.ReportTargetType.Comment);
                    await _notificationService.DeleteNotificationsByRedirectUrlAsync($"/comments/{comment.CommentId}");
                }
            }

            // Xóa report và notification liên quan đến event
            await DeleteReportsByTargetIdAndTypeAsync(eventId.ToString(), Data.Mongo.Entities.ReportTargetType.Event);
            await _notificationService.DeleteNotificationsByRedirectUrlAsync($"/events/{eventId}");
            await _notificationService.DeleteNotificationsByRedirectUrlAsync($"/admin/reports/{eventId}");

            // Xóa tất cả news liên quan đến event
            await _newsService.DeleteNewsByEventIdAsync(eventId.ToString());
            // Xóa tất cả comment liên quan đến event
            await _eventRepository.DeleteCommentsByEventIdAsync(eventId.ToString());

            // 5. Xóa event
            var deleteResult = await _eventRepository.DeleteEventAsync(eventId);
            if (!deleteResult.Success)
                return ApiResponse<bool>.Fail(422, deleteResult.ErrorMessage ?? "Cannot delete event due to business constraints");

            return ApiResponse<bool>.Success(true);
        }

        public async Task<User?> GetUserByAccountId(string accountId)
        {
            return await _mongoContext.Users.Find(u => u.AccountId == accountId).FirstOrDefaultAsync();
        }

        public async Task<string?> GetAccountIdByUserId(string userId)
        {
            var user = await _mongoContext.Users.Find(u => u.UserId.ToString() == userId).FirstOrDefaultAsync();
            return user?.AccountId;
        }

        public async Task<ApiResponse<EventResponseDto>> HideEventAsync(Guid eventId, string userId)
        {
            try
            {
                // Get the event
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                {
                    return ApiResponse<EventResponseDto>.Fail(404, "Event not found.");
                }

                // Check if user is admin or event manager of this event
                var isAdmin = await CheckIfUserIsAdmin(userId);
                var isEventManager = await _eventRepository.CheckEventManagerExistInEvent(eventId.ToString(), userId);

                if (!isAdmin && !isEventManager)
                {
                    return ApiResponse<EventResponseDto>.Fail(403, "You are not authorized to hide this event. Only event managers and admins can hide events.");
                }

                // Hide the event
                var updatedEvent = await _eventRepository.HideEventAsync(eventId);

                _logger.LogInformation("Event {EventId} hidden by user {UserId}", eventId, userId);

                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(updatedEvent));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error hiding event {EventId} by user {UserId}", eventId, userId);
                return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while hiding the event.");
            }
        }

        public async Task<ApiResponse<EventResponseDto>> ShowEventAsync(Guid eventId, string userId)
        {
            try
            {
                // Get the event
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                {
                    return ApiResponse<EventResponseDto>.Fail(404, "Event not found.");
                }

                // Check if user is admin or event manager of this event
                var isAdmin = await CheckIfUserIsAdmin(userId);
                var isEventManager = await _eventRepository.CheckEventManagerExistInEvent(eventId.ToString(), userId);

                if (!isAdmin && !isEventManager)
                {
                    return ApiResponse<EventResponseDto>.Fail(403, "You are not authorized to show this event. Only event managers and admins can show events.");
                }

                // Show the event
                var updatedEvent = await _eventRepository.ShowEventAsync(eventId);

                _logger.LogInformation("Event {EventId} shown by user {UserId}", eventId, userId);

                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(updatedEvent));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error showing event {EventId} by user {UserId}", eventId, userId);
                return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while showing the event.");
            }
        }

        private async Task<bool> CheckIfUserIsAdmin(string userId)
        {
            try
            {
                var user = await _mongoContext.Users.Find(u => u.UserId.ToString() == userId).FirstOrDefaultAsync();
                if (user == null) return false;

                var account = await _mongoContext.Accounts.Find(a => a.AccountId.ToString() == user.AccountId).FirstOrDefaultAsync();
                return account?.Role == SharedPref.Enums.Role.Admin;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if user {UserId} is admin", userId);
                return false;
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetHomeEventsAsync(PaginationRequestDto pagination, HomeEventsFilterDto? filter = null)
        {
            try
        {
                var events = await _eventRepository.GetHomeEventsAsync(filter);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
            return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while getting home events with filter");
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving home events.");
            }
        }

        public async Task<ApiResponse<bool>> IncrementSoldTicketsCountAsync(Guid eventId, int incrementAmount = 1)
        {
            try
            {
                var result = await _eventRepository.IncrementSoldTicketsCountAsync(eventId, incrementAmount);
                if (result)
                {
                    _logger.LogInformation("Incremented sold tickets count for event {EventId} by {IncrementAmount}", eventId, incrementAmount);
                    return ApiResponse<bool>.Success(true);
                }
                return ApiResponse<bool>.Fail(404, "Event not found");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error incrementing sold tickets count for event {EventId}", eventId);
                return ApiResponse<bool>.Fail(500, "An error occurred while incrementing sold tickets count");
            }
        }

        public async Task<ApiResponse<bool>> DecrementSoldTicketsCountAsync(Guid eventId, int decrementAmount = 1)
        {
            try
            {
                var result = await _eventRepository.DecrementSoldTicketsCountAsync(eventId, decrementAmount);
                if (result)
                {
                    _logger.LogInformation("Decremented sold tickets count for event {EventId} by {DecrementAmount}", eventId, decrementAmount);
                    return ApiResponse<bool>.Success(true);
                }
                return ApiResponse<bool>.Fail(404, "Event not found");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error decrementing sold tickets count for event {EventId}", eventId);
                return ApiResponse<bool>.Fail(500, "An error occurred while decrementing sold tickets count");
            }
        }

        public async Task<ApiResponse<(bool CanDelete, string? ErrorMessage)>> CanDeleteEventAsync(Guid eventId)
        {
            try
            {
                var result = await _eventRepository.CanDeleteEventAsync(eventId);
                return ApiResponse<(bool CanDelete, string? ErrorMessage)>.Success(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking if event {EventId} can be deleted", eventId);
                return ApiResponse<(bool CanDelete, string? ErrorMessage)>.Fail(500, "An error occurred while checking delete conditions");
            }
        }
        public async Task<ApiResponse<PaginatedResponseDto<CommentResponseDto>>> GetCommentsByPaginateAsync(PaginationRequestDto pagination)
        {
            try
            {
                var comments = await _eventRepository.GetAllCommentsAsync();
                var paginatedComments = await PaginateCommentsWithDetailsAsync(comments, pagination);
                return ApiResponse<PaginatedResponseDto<CommentResponseDto>>.Success(paginatedComments);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<CommentResponseDto>>.Fail(500, "An error occurred while retrieving comments.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<CommentResponseDto>>> GetCommentsWithFilterAsync(CommentFilterDto filter)
        {
            try
            {
                // Map DTO to Domain model
                var filterModel = new CommentFilterModel
                {
                    SearchTerm = filter.SearchTerm,
                    EventId = filter.EventId,
                    UserId = filter.UserId,
                    Page = filter.Page,
                    PageSize = filter.PageSize,
                    SortBy = filter.SortBy,
                    SortDescending = filter.SortDescending
                };

                // Get filtered comments from repository
                var result = await _eventRepository.GetCommentsWithFilterAsync(filterModel);

                // Map to response DTO
                var paginatedItems = new List<CommentResponseDto>();
                foreach (var comment in result.Items)
                {
                    var commentDto = await MapToCommentResponseDtoWithDetailsAsync(comment);
                    paginatedItems.Add(commentDto);
                }

                var response = new PaginatedResponseDto<CommentResponseDto>(
                    paginatedItems,
                    result.CurrentPage,
                    filter.PageSize,
                    result.TotalItems
                )
                {
                    HasNextPage = result.HasNextPage,
                    HasPreviousPage = result.HasPreviousPage
                };

                return ApiResponse<PaginatedResponseDto<CommentResponseDto>>.Success(response);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<CommentResponseDto>>.Fail(500, "An error occurred while retrieving filtered comments.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<CommentResponseDto>>> GetCommentsByEventPaginateAsync(Guid eventId, PaginationRequestDto pagination)
        {
            try
            {
                var comments = await _eventRepository.GetCommentsByEventIdAsync(eventId.ToString());
                var paginatedComments = await PaginateCommentsWithDetailsAsync(comments, pagination);
                return ApiResponse<PaginatedResponseDto<CommentResponseDto>>.Success(paginatedComments);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<CommentResponseDto>>.Fail(500, "An error occurred while retrieving comments by event.");
            }
        }

        /// <summary>
        /// Gọi AI service để ingest knowledge về event vào vector database
        /// </summary>
        /// <param name="eventId">ID của event</param>
        /// <returns>True nếu thành công</returns>
        private async Task<bool> CallAIServiceIngestKnowledgeAsync(string eventId)
        {
            try
            {
                _logger.LogInformation("Calling AI service to ingest knowledge for event: {EventId}", eventId);

                // Đọc URL của AI service từ configuration
                var aiServiceBaseUrl = _configuration["AIService:BaseUrl"];
                if (string.IsNullOrEmpty(aiServiceBaseUrl))
                {
                    _logger.LogWarning("AI service base URL not configured");
                    return false;
                }

                var aiServiceUrl = $"{aiServiceBaseUrl}/ai/ingest-knowledge";

                var requestBody = new
                {
                    eventId = eventId
                };

                var response = await _httpClient.PostAsJsonAsync(aiServiceUrl, requestBody);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    _logger.LogInformation("AI service ingest knowledge successful for event {EventId}. Response: {Response}",
                        eventId, responseContent);
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("AI service ingest knowledge failed for event {EventId}. Status: {StatusCode}, Error: {Error}",
                        eventId, response.StatusCode, errorContent);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while calling AI service ingest knowledge for event {EventId}", eventId);
                return false;
            }
        }

        public async Task<ApiResponse<CollaboratorStaticDto>> GetCollaboratorStaticAsync(string userId)
        {
            // 1. Lấy accountId từ userId
            var user = await _mongoContext.Users.Find(u => u.UserId.ToString() == userId).FirstOrDefaultAsync();
            if (user == null) return ApiResponse<CollaboratorStaticDto>.Fail(404, "User not found");
            var accountId = user.AccountId;
            // 2. Lấy attendance với role collaborator
            var attendances = await _mongoContext.Attendances.Find(a => a.AccountId == accountId && a.Role == Role.Collaborator).ToListAsync();
            var eventIds = attendances.Select(a => a.EventId).Distinct().ToList();
            if (!eventIds.Any())
            {
                return ApiResponse<CollaboratorStaticDto>.Success(new CollaboratorStaticDto
                {
                    TotalEvents = 0,
                    OngoingEvents = 0,
                    UpcomingEvents = 0,
                    CompletedEvents = 0,
                    TotalCheckIns = 0
                });
            }
            // 3. Lấy thông tin event để phân loại
            var now = DateTime.UtcNow.Date;
            var events = await _mongoContext.Events.Find(e => eventIds.Contains(e.EventId.ToString())).ToListAsync();
            int ongoing = events.Count(e => e.StartAt.Date <= now && e.EndAt.Date >= now);
            int upcoming = events.Count(e => e.StartAt.Date > now);
            int completed = events.Count(e => e.EndAt.Date < now);
            // 4. Đếm check-in log theo userId
            int totalCheckIns = (int)await _mongoContext.CheckInLogs.CountDocumentsAsync(c => c.CheckInBy == userId);
            // 5. Tổng hợp kết quả
            var dto = new CollaboratorStaticDto
            {
                TotalEvents = eventIds.Count,
                OngoingEvents = ongoing,
                UpcomingEvents = upcoming,
                CompletedEvents = completed,
                TotalCheckIns = totalCheckIns,
                GeneratedAt = DateTime.UtcNow
            };
            return ApiResponse<CollaboratorStaticDto>.Success(dto);
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetCompletedEventsAsync(PaginationRequestDto pagination, EventStatusFilterDto? filter = null)
        {
            try
            {
                var events = await _eventRepository.GetCompletedEventsAsync(filter);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving pending events.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetCompletedEventsByUserAsync(string userId, PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetCompletedEventsByUserAsync(userId);
                var paginatedEvents = await PaginateEventsWithDetailsAsync(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving completed events.");
            }
        }

        // NEW: Global search method for both Event and News
        public async Task<ApiResponse<List<SearchResultDto>>> GlobalSearchAsync(string searchTerm)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchTerm))
                {
                    return ApiResponse<List<SearchResultDto>>.Success(new List<SearchResultDto>());
                }

                // Search for events and news concurrently
                var eventsTask = _eventRepository.SearchEventsByKeywordAsync(searchTerm);
                var newsTask = _eventRepository.SearchNewsByKeywordAsync(searchTerm);

                await Task.WhenAll(eventsTask, newsTask);

                var events = await eventsTask;
                var news = await newsTask;

                var results = new List<SearchResultDto>();

                // Add events first (priority)
                foreach (var @event in events)
                {
                    results.Add(new SearchResultDto
                    {
                        Id = @event.EventId.ToString(),
                        Name = @event.EventName,
                        Description = @event.EventDescription,
                        Type = "event",
                        ImageUrl = !string.IsNullOrWhiteSpace(@event.EventCoverImageUrl) 
                            ? @event.EventCoverImageUrl 
                            : "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars//f2247cf7-105b-439d-a2a1-d7490fca53b1.jpg",
                        Date = @event.StartAt
                    });
                }

                // Add news
                foreach (var newsItem in news)
                {
                    results.Add(new SearchResultDto
                    {
                        Id = newsItem.NewsId.ToString(),
                        Name = newsItem.NewsTitle,
                        Description = newsItem.NewsDescription,
                        Type = "news",
                        ImageUrl = !string.IsNullOrWhiteSpace(newsItem.ImageUrl) 
                            ? newsItem.ImageUrl 
                            : "https://oqijlbtsoeobnditrqxf.supabase.co/storage/v1/object/public/avatars//f2247cf7-105b-439d-a2a1-d7490fca53b1.jpg",
                        Date = newsItem.CreatedAt
                    });
                }

                // Sort by date (newest first) and limit to 20 results
                var sortedResults = results
                    .OrderByDescending(r => r.Date)
                    .Take(20)
                    .ToList();

                return ApiResponse<List<SearchResultDto>>.Success(sortedResults);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during global search for term: {SearchTerm}", searchTerm);
                return ApiResponse<List<SearchResultDto>>.Fail(500, "An error occurred while performing the search.");
            }
        }
    }
} 