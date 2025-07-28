using SharedPref.Enums;

using EventService.Application.Common;

namespace EventService.Application.DTOs.Responses
{
    public class EventResponseDto
    {
        public Guid EventId { get; set; }
        public string EventName { get; set; } = null!;
        public string EventDescription { get; set; } = null!;
        public string EventCoverImageUrl { get; set; } = null!;
        public string EventLocation { get; set; } = null!;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public List<string> Tags { get; set; } = new();
        public List<string> CategoryIds { get; set; } = new();
        public List<string>? CategoryName { get; set; } = new ();
        public List<EventContentDto> Contents { get; set; } = new();
        public EventTime IsApproved { get; set; }
        public string? ApprovedBy { get; set; }
        public string? ApprovedByName { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? RejectionReason { get; set; }
        public bool IsActive { get; set; }
        public bool IsCancelled { get; set; }
        public string CreatedBy { get; set; } = null!;
        public string? CreateByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? BankAccount { get; set; }
        public string? BankAccountName { get; set; }
        public string? BankName { get; set; }
    }
} 