using Data.Mongo.Entities;
using EventService.Application.DTOs.Requests;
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

namespace EventService.Infrastructure.Services
{
    public class EventService : IEventService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IStorageService _storageService;
        private readonly ILogger<EventService> _logger;
        private readonly INotificationService _notificationService;

        public EventService(
            IEventRepository eventRepository, 
            IStorageService storageService,
            ILogger<EventService> logger,
            INotificationService notificationService)
        {
            _eventRepository = eventRepository;
            _storageService = storageService;
            _logger = logger;
            _notificationService = notificationService;
        }

        public async Task<ApiResponse<EventResponseDto>> CreateEventAsync(CreateEventDto createEventDto, string createdBy)
        {
            try
            {
                _logger.LogInformation("Starting event creation process. CreatedBy: {CreatedBy}", createdBy);
                _logger.LogInformation("Event details: Name={EventName}, StartAt={StartAt}, EndAt={EndAt}", 
                    createEventDto.EventName, createEventDto.StartAt, createEventDto.EndAt);

                // Validate creator exists
                var creatorExists = await _eventRepository.CheckUserExist(createdBy);
                _logger.LogInformation("Creator existence check: {CreatorExists}", creatorExists);
                
                if (!creatorExists)
                {
                    _logger.LogWarning("Creator not found. CreatedBy: {CreatedBy}", createdBy);
                    return ApiResponse<EventResponseDto>.Fail(404, $"Creator with ID {createdBy} not found.");
                }

                // Validate dates
                if (createEventDto.EndAt <= createEventDto.StartAt)
                {
                    _logger.LogWarning("Invalid event dates. StartAt={StartAt}, EndAt={EndAt}", 
                        createEventDto.StartAt, createEventDto.EndAt);
                    return ApiResponse<EventResponseDto>.Fail(400, "End date must be after start date.");
                }

                if (createEventDto.StartAt <= DateTime.UtcNow)
                {
                    _logger.LogWarning("Start date is in the past. StartAt={StartAt}, CurrentTime={CurrentTime}", 
                        createEventDto.StartAt, DateTime.UtcNow);
                    return ApiResponse<EventResponseDto>.Fail(400, "Start date must be in the future.");
                }

                // Validate categories
                _logger.LogInformation("Validating categories. CategoryIds: {@CategoryIds}", createEventDto.CategoryIds);
                foreach (var categoryId in createEventDto.CategoryIds)
                {
                    if (!Guid.TryParse(categoryId, out Guid categoryGuid))
                    {
                        _logger.LogWarning("Invalid category ID format. CategoryId: {CategoryId}", categoryId);
                        return ApiResponse<EventResponseDto>.Fail(400, $"Invalid category ID format: {categoryId}");
                    }

                    var category = await _eventRepository.GetCategoryByIdAsync(categoryGuid);
                    if (category == null)
                    {
                        _logger.LogWarning("Category not found. CategoryId: {CategoryId}", categoryId);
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
                    BankAccount = createEventDto.BankAccount
                };

                _logger.LogInformation("Created event entity. EventId: {EventId}", @event.EventId);

                // Validate event contents
                if (!@event.ValidateContents())
                {
                    _logger.LogWarning("Invalid event contents. Contents: {@Contents}", @event.Contents);
                    return ApiResponse<EventResponseDto>.Fail(400, "Invalid event contents. Maximum 5 sections allowed and positions must be unique between 1-5.");
                }

                // Save event to database
                _logger.LogInformation("Saving event to database. EventId: {EventId}", @event.EventId);
                var result = await _eventRepository.CreateEventAsync(@event);
                
                if (result == null)
                {
                    _logger.LogError("Failed to save event to database. EventId: {EventId}", @event.EventId);
                    return ApiResponse<EventResponseDto>.Fail(500, "Failed to create event in database.");
                }

                _logger.LogInformation("Successfully created event. EventId: {EventId}", result.EventId);
                // Send notification to admin
                try
                {
                    _logger.LogInformation("Sending notification to admin about new event: {EventName}", result.EventName);
                    var notificationResult = await _notificationService.SendAdminNewEventNotificationAsync(
                        result.EventName,
                        result.EventId,
                        result.CreatedBy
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
                _logger.LogError(ex, "Error creating event. CreatedBy: {CreatedBy}", createdBy);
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
                var paginatedEvents = PaginateEvents(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving events by creator.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetPendingEventsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetPendingEventsAsync();
                var paginatedEvents = PaginateEvents(events, pagination);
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
                _logger.LogInformation("Starting event approval process. EventId: {EventId}, AdminId: {AdminId}, ApprovalStatus: {ApprovalStatus}", 
                    eventId, adminId, approveEventDto.IsApproved);

                if(approveEventDto.IsApproved == EventTime.Pending)
                {
                    _logger.LogWarning("Invalid approval status. EventId: {EventId}, Status: {Status}", 
                        eventId, approveEventDto.IsApproved);
                    return ApiResponse<EventResponseDto>.Fail(400, "You must Approved or Rejected this event.");
                }

                // Log before fetching event
                _logger.LogInformation("Attempting to fetch event from database. EventId: {EventId}", eventId);
                
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                
                // Log after fetching event
                if (@event == null)
                {
                    _logger.LogError("Event not found in database. EventId: {EventId}", eventId);
                    return ApiResponse<EventResponseDto>.Fail(404, $"Event with ID {eventId} not found.");
                }
                
                _logger.LogInformation("Successfully fetched event. EventId: {EventId}, Name: {EventName}, CurrentStatus: {CurrentStatus}", 
                    eventId, @event.EventName, @event.IsApproved);

                if (@event.IsApproved == EventTime.Approved && approveEventDto.IsApproved == EventTime.Approved)
                {
                    _logger.LogWarning("Event already approved. EventId: {EventId}, CurrentStatus: {CurrentStatus}", 
                        eventId, @event.IsApproved);
                    return ApiResponse<EventResponseDto>.Fail(403, "Event has already been approved");
                }

                // Log before updating event status
                _logger.LogInformation("Updating event status. EventId: {EventId}, NewStatus: {NewStatus}, RejectionReason: {RejectionReason}", 
                    eventId, approveEventDto.IsApproved, approveEventDto.RejectionReason);

                @event.IsApproved = approveEventDto.IsApproved;
                @event.ApprovedBy = adminId;
                @event.ApprovedAt = DateTime.UtcNow;
                @event.RejectionReason = approveEventDto.IsApproved == EventTime.Rejected ? approveEventDto.RejectionReason : null;

                var em = new EventManager
                {
                    EMId = Guid.NewGuid(),
                    EventId = eventId.ToString(),
                    AccountId = @event.CreatedBy,
                    Permisson = Permisson.Owner,
                    AddedBy = adminId,
                    AddedAt = DateTime.UtcNow
                };

                var checkEM = await _eventRepository.CheckEventManagerExistInEvent(@event.EventId.ToString(), em.AccountId);
                if (checkEM is true)
                {
                    _logger.LogWarning("Event manager already exists. EventId: {EventId}, AccountId: {AccountId}", 
                        eventId, em.AccountId);
                    return ApiResponse<EventResponseDto>.Fail(400, "Event Manager already exists for this event.");
                }

                var eM = await _eventRepository.CreateEventManagerAsync(em);
                if (eM == null)
                {
                    _logger.LogError("Failed to create event manager. EventId: {EventId}, AccountId: {AccountId}", 
                        eventId, em.AccountId);
                    return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while creating event manager.");
                }

                _logger.LogInformation("Successfully created event manager. EMId: {EMId}", eM.EMId);

                // Log before updating event
                _logger.LogInformation("Updating event in database. EventId: {EventId}", eventId);
                
                var result = await _eventRepository.UpdateEventAsync(@event);
                
                if (result == null)
                {
                    _logger.LogError("Failed to update event in database. EventId: {EventId}", eventId);
                    return ApiResponse<EventResponseDto>.Fail(500, "Failed to update event in database.");
                }

                _logger.LogInformation("Successfully updated event. EventId: {EventId}, NewStatus: {NewStatus}", 
                    eventId, result.IsApproved);

                // Send notification to event manager
                try
                {
                    _logger.LogInformation("Sending approval notification to event manager {EventManagerId} for event {EventName}", 
                        @event.CreatedBy, @event.EventName);
                    
                    var notificationResult = await _notificationService.SendEventApprovalNotificationAsync(
                        @event.CreatedBy,
                        @event.EventName,
                        @event.EventId,
                        approveEventDto.IsApproved == EventTime.Approved,
                        approveEventDto.RejectionReason
                    );

                    if (!notificationResult.Flag)
                    {
                        _logger.LogWarning("Failed to send approval notification to event manager. Error: {Error}", 
                            notificationResult.Message);
                    }
                    else
                    {
                        _logger.LogInformation("Successfully sent approval notification to event manager");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending approval notification to event manager. EventId: {EventId}, EventManagerId: {EventManagerId}", 
                        eventId, @event.CreatedBy);
                }

                _logger.LogInformation("Event approval process completed successfully. EventId: {EventId}", eventId);
                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ApproveEventAsync. EventId: {EventId}, AdminId: {AdminId}", eventId, adminId);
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

                if(@event.IsApproved != EventTime.Approved || @event.IsCancelled == true)
                {
                    return ApiResponse<bool>.Fail(403, "Only approved events that are not canceled can add new Event Manager.");
                }

                if(@event.EndAt < DateTime.UtcNow)
                {
                    return ApiResponse<bool>.Fail(403, "Event has already ended. Cannot add new Event Manager.");
                }

                if(@event.CreatedBy != eventOwner)
                {
                    var account = await _eventRepository.GetAccountByAccountId(eventOwner);
                    if (account == null || account.Role != Role.Admin)
                        return ApiResponse<bool>.Fail(403, "Only the event creator or Admin can add new Event Manager.");
                }

                var checkEM = await _eventRepository.CheckEventManagerExistInEvent(@event.EventId.ToString(), newEMId);
                if (checkEM is true)
                {
                    return ApiResponse<bool>.Fail(400, "Event Manager already exists for this event.");
                }
                var newEm = await _eventRepository.GetAccountByAccountId(newEMId);
                if (newEm == null)
                    return ApiResponse<bool>.Fail(404, $"Account with ID {newEMId} not found.");
                if (newEm.Role != Role.EventManager && newEm.Role != Role.Admin)
                    return ApiResponse<bool>.Fail(403, "Only accounts with Event Manager or Admin role can be added as Event Manager.");

                var em = new EventManager
                {
                    EMId = Guid.NewGuid(),
                    EventId = eventId.ToString(),
                    AccountId = newEMId,
                    Permisson = Permisson.Manager,
                    AddedBy = eventOwner,
                    AddedAt = DateTime.UtcNow
                };
                var eM = await _eventRepository.CreateEventManagerAsync(em);
                if (eM == null)
                {
                    return ApiResponse<bool>.Fail(500, "An error occurred while adding event manager.");
                }
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, ex.Message);
            }
        }
        public async Task<ApiResponse<bool>> DeleteEventManagerAsync(string id)
        {
            try
            {              
                var result = await _eventRepository.DeleteEventManagerAsync(id);
                if (result == false)
                {
                    return ApiResponse<bool>.Fail(500, "An error occurred while deleting event manager.");
                }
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
                var checkEM = await _eventRepository.CheckEventManagerExistInEvent(@event.EventId.ToString(), newECId);
                if (checkEM is true)
                {
                    return ApiResponse<bool>.Fail(400, "Event Collaborator already exists for this event.");
                }
                var newEc = await _eventRepository.GetAccountByAccountId(newECId);
                if (newEc == null)
                    return ApiResponse<bool>.Fail(404, $"Account with ID {newECId} not found.");
                if (newEc.Role != Role.Customer)
                    return ApiResponse<bool>.Fail(403, "Can not add Event Manager or Admin as Event Collaborator.");

                var EC = new EventCollaborator
                {
                    ECId = Guid.NewGuid(),
                    EventId = eventId.ToString(),
                    AccountId = newECId,
                    AddedBy = eventOwner,
                    AddedAt = DateTime.UtcNow
                };
                var newEC = await _eventRepository.CreateEventCollaboratorAsync(EC);
                if (newEC == null)
                {
                    return ApiResponse<bool>.Fail(500, "An error occurred while adding event collaborator.");
                }
                return ApiResponse<bool>.Success(true);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, ex.Message);
            }
        }
        public async Task<ApiResponse<bool>> DeleteEventCollaboratorAsync(string id)
        {
            try
            {
                var result = await _eventRepository.DeleteEventCollaboratorAsync(id);
                if (result == false)
                {
                    return ApiResponse<bool>.Fail(500, "An error occurred while deleting event collaborator.");
                }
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
                var eventDetail = _eventRepository.GetEventByIdAsync(Guid.Parse(eventId));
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
               
                if (!@event.IsActive || @event.IsCancelled)
                    return ApiResponse<bool>.Fail(400, "Event is either inactive or already cancelled.");
                             
                /*if (@event.CreatedBy != userId || account?.Role != Role.Admin)
                    return ApiResponse<bool>.Fail(403, "Only the event creator or Admin can cancel the event.");*/
                if (@event.CreatedBy != userId)
                {
                    var account = await _eventRepository.GetAccountByAccountId(userId);
                    if (account == null || account.Role != Role.Admin)
                        return ApiResponse<bool>.Fail(403, "Only the event creator or Admin can cancel the event.");
                }
                @event.IsApproved = EventTime.Rejected;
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

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetApprovedEventsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetApprovedEventsAsync();
                var paginatedEvents = PaginateEvents(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while retrieving approved events.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetRejectedEventsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetRejectedEventsAsync();
                var paginatedEvents = PaginateEvents(events, pagination);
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
                var paginatedEvents = PaginateEvents(events, pagination);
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
                var paginatedEvents = PaginateEvents(events, pagination);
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
                var paginatedEvents = PaginateEvents(events, pagination);
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Success(paginatedEvents);
            }
            catch (Exception ex)
            {
                return ApiResponse<PaginatedResponseDto<EventResponseDto>>.Fail(500, "An error occurred while searching events.");
            }
        }

        public async Task<ApiResponse<PaginatedResponseDto<EventResponseDto>>> GetCanceledEventsAsync(PaginationRequestDto pagination)
        {
            try
            {
                var events = await _eventRepository.GetCanceledEventsAsync();
                var paginatedEvents = PaginateEvents(events, pagination);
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
                var paginatedEvents = PaginateEvents(events, pagination);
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
                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(updatedEvent));
            }
            catch (Exception ex)
            {
                return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while updating the event.");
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
                CurrentPage = currentPage,
                HasNextPage = currentPage < totalPages,
                HasPreviousPage = currentPage > 1
            };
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
                    var notificationResult = await _notificationService.SendAdminNewReportNotificationAsync(
                        reporterId,
                        "Comment",
                        commentId,
                        reportDto.Reason
                    );

                    if (!notificationResult.Flag)
                    {
                        _logger.LogWarning("[ReportCommentAsync] Failed to send notification to admin. Error: {Error}", notificationResult.Message);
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
                var comment = new Comment
                {
                    CommentId = Guid.NewGuid(),
                    EventId = createCommentDto.EventId,
                    UserId = accountId,
                    Content = createCommentDto.Content,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _eventRepository.CreateCommentAsync(comment);
                return ApiResponse<CommentResponseDto>.Success(MapToCommentResponseDto(result));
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

                if (!isAdmin && comment.UserId != accountId)
                    return ApiResponse<CommentResponseDto>.Fail(403, "You are not authorized to update this comment.");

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

        public async Task<ApiResponse<bool>> DeleteCommentAsync(Guid commentId, string accountId)
        {
            try
            {
                var comment = await _eventRepository.GetCommentByIdAsync(commentId);
                if (comment == null)
                    return ApiResponse<bool>.Fail(404, "Comment not found.");

                if (comment.UserId != accountId)
                    return ApiResponse<bool>.Fail(403, "You are not authorized to delete this comment.");

                var result = await _eventRepository.DeleteCommentAsync(commentId);
                return ApiResponse<bool>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<bool>.Fail(500, "An error occurred while deleting the comment.");
            }
        }

        public async Task<ApiResponse<List<CommentResponseDto>>> GetCommentsByEventIdAsync(string eventId)
        {
            try
            {
                var comments = await _eventRepository.GetCommentsByEventIdAsync(eventId);
                return ApiResponse<List<CommentResponseDto>>.Success(comments.Select(MapToCommentResponseDto).ToList());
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

                return ApiResponse<CommentResponseDto>.Success(MapToCommentResponseDto(comment));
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
    }
} 