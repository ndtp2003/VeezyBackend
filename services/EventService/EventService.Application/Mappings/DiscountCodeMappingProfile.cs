using Data.Mongo.Entities;
using EventService.Application.DTOs.Requests;
using EventService.Application.DTOs.Responses;
using EventService.Application.Common;
using SharedPref.Enums;

namespace EventService.Application.Mappings
{
    public static class DiscountCodeMappingProfile
    {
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

        public static DiscountCodeResponseDto MapToResponseWithEventNameDto(DiscountCode discountCode, string? eventName)
        {
            return new DiscountCodeResponseDto
            {
                DiscountId = discountCode.DiscountId,
                EventId = discountCode.EventId,
                EventName = eventName ?? string.Empty,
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