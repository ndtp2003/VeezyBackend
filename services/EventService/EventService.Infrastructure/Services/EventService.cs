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

namespace EventService.Infrastructure.Services
{
    public class EventService : IEventService
    {
        private readonly IEventRepository _eventRepository;
        private readonly IStorageService _storageService;

        public EventService(IEventRepository eventRepository, IStorageService storageService)
        {
            _eventRepository = eventRepository;
            _storageService = storageService;
        }

        public async Task<ApiResponse<EventResponseDto>> CreateEventAsync(CreateEventDto createEventDto, string createdBy)
        {
            try
            {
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

                if (!@event.ValidateDateTime())
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "Invalid event dates. End date must not be in the past and must be after start date.");
                }

                if (!@event.ValidateContents())
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "Invalid event contents. Maximum 5 sections allowed and positions must be unique between 1-5.");
                }

                var result = await _eventRepository.CreateEventAsync(@event);
                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while creating the event.");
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
                if(approveEventDto.IsApproved == EventTime.Pending)
                {
                    return ApiResponse<EventResponseDto>.Fail(400, "You must Approved or Rejected this event.");
                }
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                    return ApiResponse<EventResponseDto>.Fail(404, $"Event with ID {eventId} not found.");
                if (@event.IsApproved == EventTime.Approved && approveEventDto.IsApproved == EventTime.Approved)
                    return ApiResponse<EventResponseDto>.Fail(403, "Event has already been approved");
                @event.IsApproved = approveEventDto.IsApproved;
                @event.ApprovedBy = adminId;
                @event.ApprovedAt = DateTime.UtcNow;
                @event.RejectionReason = approveEventDto.IsApproved == EventTime.Rejected ? approveEventDto.RejectionReason : null ;

                var em = new EventManager
                {
                    EMId = Guid.NewGuid(),
                    EventId = eventId.ToString(),
                    AccountId = @event.CreatedBy,
                    Permisson = Permisson.Owner, // Assuming admin has full permissions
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
                var result = await _eventRepository.UpdateEventAsync(@event);
                return ApiResponse<EventResponseDto>.Success(EventMappingProfile.MapToResponseDto(result));
            }
            catch (Exception ex)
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
    }
} 