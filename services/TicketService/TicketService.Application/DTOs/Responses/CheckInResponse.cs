namespace TicketService.Application.DTOs.Responses;

public class CheckInResponse
{
    public string IssuedId { get; set; } = null!;
    public string TicketId { get; set; } = null!;
    public string EventId { get; set; } = null!;
    public string QrCode { get; set; } = null!;
    public bool Used { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public string? CheckedInBy { get; set; }
    public string? FaceImageUrl { get; set; }
    public string? IssuedToEmail { get; set; }
    public string Status { get; set; } = null!;
    public string Message { get; set; } = null!;
    
    // Additional info for UI
    public string? EventName { get; set; }
    public string? TicketName { get; set; }
    public string? CustomerName { get; set; }
} 