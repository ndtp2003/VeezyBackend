using EventService.Application.Common;

namespace EventService.Application.DTOs.Requests
{
    public class CreateEventDto
    {
        public string EventName { get; set; } = null!;
        public string EventDescription { get; set; } = null!;
        public string EventCoverImageUrl { get; set; } = null!;
        public string EventLocation { get; set; } = null!;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public List<string> Tags { get; set; } = new();
        public List<string> CategoryIds { get; set; } = new();
        public List<EventContentDto> Contents { get; set; } = new();
        public string? BankAccount { get; set; }
        public string? BankAccountName { get; set; }
        public string? BankName { get; set; }
    }
} 