using Data.Mongo.Entities;
using EventService.Application.DTOs;
using EventService.Application.Interfaces;
using SharedPref.Utils;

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

        public async Task<EventResponseDto> CreateEventAsync(CreateEventDto createEventDto, string createdBy)
        {
            var @event = new Event
            {
                EventId = Guid.NewGuid(),
                EventName = createEventDto.EventName,
                EventDescription = createEventDto.EventDescription,
                EventCoverImageUrl = createEventDto.EventCoverImageUrl,
                EventLocation = createEventDto.EventLocation,
                StartAt = TimeUtils.ConvertToUtc(createEventDto.StartAt),
                EndAt = TimeUtils.ConvertToUtc(createEventDto.EndAt),
                Tags = createEventDto.Tags.Select(t => t.ToLower()).ToList(),
                CategoryIds = createEventDto.CategoryIds,
                Contents = createEventDto.Contents.Select(c => new EventContent
                {
                    Position = c.Position,
                    Description = c.Description,
                    ImageUrl = c.ImageUrl
                }).ToList(),
                IsApproved = false,
                IsActive = true,
                IsCancelled = false,
                CreatedBy = createdBy,
                CreatedAt = DateTime.UtcNow,
                BankAccount = createEventDto.BankAccount
            };

            if (!@event.ValidateContents())
            {
                throw new ArgumentException("Invalid event contents. Maximum 5 sections allowed and positions must be unique between 1-5.");
            }

            var result = await _eventRepository.CreateEventAsync(@event);
            return MapToResponseDto(result);
        }

        public async Task<EventResponseDto> GetEventByIdAsync(Guid eventId)
        {
            var @event = await _eventRepository.GetEventByIdAsync(eventId);
            if (@event == null)
                throw new KeyNotFoundException($"Event with ID {eventId} not found.");

            return MapToResponseDto(@event);
        }

        public async Task<List<EventResponseDto>> GetEventsByCreatorAsync(string creatorId)
        {
            var events = await _eventRepository.GetEventsByCreatorAsync(creatorId);
            return events.Select(MapToResponseDto).ToList();
        }

        public async Task<List<EventResponseDto>> GetPendingEventsAsync()
        {
            var events = await _eventRepository.GetPendingEventsAsync();
            return events.Select(MapToResponseDto).ToList();
        }

        public async Task<EventResponseDto> ApproveEventAsync(Guid eventId, ApproveEventDto approveEventDto, string adminId)
        {
            var @event = await _eventRepository.GetEventByIdAsync(eventId);
            if (@event == null)
                throw new KeyNotFoundException($"Event with ID {eventId} not found.");

            @event.IsApproved = approveEventDto.IsApproved;
            @event.ApprovedBy = adminId;
            @event.ApprovedAt = DateTime.UtcNow;
            @event.RejectionReason = approveEventDto.IsApproved ? null : approveEventDto.RejectionReason;

            var result = await _eventRepository.UpdateEventAsync(@event);
            return MapToResponseDto(result);
        }

        public async Task<bool> CancelEventAsync(Guid eventId, string userId)
        {
            var @event = await _eventRepository.GetEventByIdAsync(eventId);
            if (@event == null)
                throw new KeyNotFoundException($"Event with ID {eventId} not found.");

            if (@event.CreatedBy != userId)
                throw new UnauthorizedAccessException("Only the event creator can cancel the event.");

            @event.IsCancelled = true;
            await _eventRepository.UpdateEventAsync(@event);
            return true;
        }

        public async Task<List<EventResponseDto>> GetApprovedEventsAsync()
        {
            var events = await _eventRepository.GetApprovedEventsAsync();
            return events.Select(MapToResponseDto).ToList();
        }

        public async Task<List<EventResponseDto>> GetRejectedEventsAsync()
        {
            var events = await _eventRepository.GetRejectedEventsAsync();
            return events.Select(MapToResponseDto).ToList();
        }

        public async Task<List<EventResponseDto>> GetEventsByCategoryAsync(string categoryId)
        {
            var events = await _eventRepository.GetEventsByCategoryAsync(categoryId);
            return events.Select(MapToResponseDto).ToList();
        }

        public async Task<List<EventResponseDto>> SearchEventsAsync(EventSearchCriteria criteria)
        {
            var events = await _eventRepository.SearchEventsAsync(criteria);
            return events.Select(MapToResponseDto).ToList();
        }

        private static EventResponseDto MapToResponseDto(Event @event)
        {
            return new EventResponseDto
            {
                EventId = @event.EventId,
                EventName = @event.EventName,
                EventDescription = @event.EventDescription,
                EventCoverImageUrl = @event.EventCoverImageUrl,
                EventLocation = @event.EventLocation,
                StartAt = @event.GetStartAtInVietnamTime(),
                EndAt = @event.GetEndAtInVietnamTime(),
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