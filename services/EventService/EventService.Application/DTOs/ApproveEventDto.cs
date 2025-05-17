namespace EventService.Application.DTOs
{
    public class ApproveEventDto
    {
        public bool IsApproved { get; set; }
        public string? RejectionReason { get; set; }
    }
} 