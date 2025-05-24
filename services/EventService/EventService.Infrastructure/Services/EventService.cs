using Data.Mongo.Entities;
using EventService.Application.DTOs;
using EventService.Application.Interfaces;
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
                return ApiResponse<EventResponseDto>.Success(MapToResponseDto(result));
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

                return ApiResponse<EventResponseDto>.Success(MapToResponseDto(@event));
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
                var @event = await _eventRepository.GetEventByIdAsync(eventId);
                if (@event == null)
                    return ApiResponse<EventResponseDto>.Fail(404, $"Event with ID {eventId} not found.");

                @event.IsApproved = approveEventDto.IsApproved;
                @event.ApprovedBy = adminId;
                @event.ApprovedAt = DateTime.UtcNow;
                @event.RejectionReason = approveEventDto.IsApproved == EventTime.Rejected ? null : approveEventDto.RejectionReason;

                var result = await _eventRepository.UpdateEventAsync(@event);
                return ApiResponse<EventResponseDto>.Success(MapToResponseDto(result));
            }
            catch (Exception ex)
            {
                return ApiResponse<EventResponseDto>.Fail(500, "An error occurred while approving the event.");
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

        private PaginatedResponseDto<EventResponseDto> PaginateEvents(List<Event> events, PaginationRequestDto pagination)
        {
            var totalItems = events.Count;
            var totalPages = (int)Math.Ceiling(totalItems / (double)pagination.PageSize);
            var currentPage = pagination.Page;
            
            var paginatedItems = events
                .Skip((currentPage - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .Select(MapToResponseDto)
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

        private EventResponseDto MapToResponseDto(Event @event)
        {
            return new EventResponseDto
            {
                EventId = @event.EventId,
                EventName = @event.EventName,
                EventDescription = @event.EventDescription,
                EventCoverImageUrl = @event.EventCoverImageUrl,
                EventLocation = @event.EventLocation,
                StartAt = @event.StartAt,
                EndAt = @event.EndAt,
                Tags = @event.Tags,
                CategoryIds = @event.CategoryIds,
                Contents = @event.Contents.Select(c => new EventContentDto
                {
                    Position = c.Position,
                    Description = c.Description,
                    ImageUrl = c.ImageUrl
                }).ToList(),
                IsApproved = @event.IsApproved,
                ApprovedBy = @event.ApprovedBy,
                ApprovedAt = @event.ApprovedAt,
                RejectionReason = @event.RejectionReason,
                IsActive = @event.IsActive,
                IsCancelled = @event.IsCancelled,
                CreatedBy = @event.CreatedBy,
                CreatedAt = @event.GetCreatedAtInVietnamTime(),
                BankAccount = @event.BankAccount
            };
        }
    }
} 