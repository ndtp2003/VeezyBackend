using Data.Mongo.Entities;
using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using SharedPref.Enums;
using EventService.Application.Interfaces;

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
                BankAccount = @event.BankAccount,
                BankAccountName = @event.BankAccountName,
                BankName = @event.BankName
            };
        }

        public static async Task<EventResponseDto> MapToResponseDtoWithDetailsAsync(Event @event, IEventRepository eventRepository)
        {
            var baseDto = MapToResponseDto(@event);
            
            // Populate CategoryNames
            var categoryNames = new List<string>();
            foreach (var categoryId in @event.CategoryIds)
            {
                if (Guid.TryParse(categoryId, out var categoryGuid))
                {
                    var category = await eventRepository.GetCategoryByIdAsync(categoryGuid);
                    if (category != null)
                    {
                        categoryNames.Add(category.CategoryName);
                    }
                }
            }
            baseDto.CategoryName = categoryNames;

            // Populate CreateByName
            if (!string.IsNullOrEmpty(@event.CreatedBy))
            {
                baseDto.CreateByName = await eventRepository.GetUserNameByIdAsync(@event.CreatedBy);
            }

            // Populate ApprovedByName
            if (!string.IsNullOrEmpty(@event.ApprovedBy))
            {
                baseDto.ApprovedByName = await eventRepository.GetUserNameByIdAsync(@event.ApprovedBy);
            }

            return baseDto;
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

        public static DiscountCodeResponseDto MapToResponseDto(DiscountCode discountCode)
        {
            return new DiscountCodeResponseDto
            {
                DiscountId = discountCode.DiscountId,
                EventId = discountCode.EventId,
                Code = discountCode.Code,
                DiscountType = discountCode.DiscountType,
                Value = discountCode.Value,
                Minimum = discountCode.Minimum,
                Maximum = discountCode.Maximum,
                MaxUsage = discountCode.MaxUsage,
                UsedCount = discountCode.UsedCount,
                ExpiredAt = discountCode.GetExpiredAtInVietnamTime(),
                CreatedAt = discountCode.GetCreatedAtInVietnamTime()
            };
        }
    }
} 