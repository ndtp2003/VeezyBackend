using SharedPref.Enums;

namespace EventService.Application.DTOs.Requests
{
    public class ApproveEventDto
    {
        public EventTime IsApproved { get; set; }
        public string? RejectionReason { get; set; }
    }
} 