using Data.Mongo.Entities;
using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;

namespace EventService.Application.Mappings
{
    public static class EventMappingProfile
    {
        public static EventResponseDto MapToResponseDto(Event @event)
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

        public static CategoryResponseDto MapToResponseDto(Category category)
        {
            return new CategoryResponseDto
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                CategoryDescription = category.CategoryDescription
            };
        }
    }
} 