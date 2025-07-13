namespace TicketService.Application.DTOs.Responses;

public class CheckInByFaceResponse
{
    public string OrderId { get; set; } = null!;
    public string EventId { get; set; } = null!;
    public string? CustomerName { get; set; }
    public int TotalTickets { get; set; }
    public int SuccessfulCheckins { get; set; }
    public int AlreadyCheckedIn { get; set; }
    public List<TicketCheckInDetail> CheckinDetails { get; set; } = new();
}

public class TicketCheckInDetail
{
    public string TicketCode { get; set; } = null!;
    public string? TicketType { get; set; }
    public string Status { get; set; } = null!; // "success", "already_checked_in", "failed"
    public string Message { get; set; } = null!;
    
    // Previous check-in details (for already checked-in tickets)
    public PreviousCheckInInfo? PreviousCheckIn { get; set; }
}

public class PreviousCheckInInfo
{
    public DateTime? CheckedInAt { get; set; }
    public string? CheckedInBy { get; set; }
    public string? CheckerName { get; set; }
    public string? CheckInMethod { get; set; }
} 