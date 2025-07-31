using SharedPref.Enums;

namespace EventService.Application.DTOs.Responses
{
    public class DiscountCodeResponseDto
    {
        public Guid DiscountId { get; set; }
        public string EventId { get; set; } = null!;
        public string EventName { get; set; } = null!;
        public string Code { get; set; } = null!;
        public DiscountType DiscountType { get; set; }
        public decimal Value { get; set; }
        public decimal? Minimum { get; set; }
        public decimal? Maximum { get; set; }
        public int MaxUsage { get; set; }
        public int UsedCount { get; set; }
        public DateTime ExpiredAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsExpired => DateTime.UtcNow > ExpiredAt;
        public bool IsAvailable => UsedCount < MaxUsage && !IsExpired;
        public int RemainingUsage => Math.Max(0, MaxUsage - UsedCount);
    }
} 