namespace TicketService.Application.DTOs.Responses;

public class CheckInHistoryResponseDto
{
    public string IssuedId { get; set; } = null!;
    public Guid CheckInLogId { get; set; }
    public string QrCode { get; set; } = null!;
    public string TicketId { get; set; } = null!;
    public string EventId { get; set; } = null!;
    public DateTime? CheckedInAt { get; set; }
    public string? CheckedInBy { get; set; } // User ID
    public string? CheckerName { get; set; } // Tên người check-in
    public string? TicketName { get; set; }
    public string? EventName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerName { get; set; }
    public string CheckInMethod { get; set; } = null!; // QrCode, FaceRecognition, etc.
    public bool Used { get; set; }
    public string Status { get; set; } = null!; // "Checked In" or "Not Checked In"
    public DateTime CreatedAt { get; set; }
} 