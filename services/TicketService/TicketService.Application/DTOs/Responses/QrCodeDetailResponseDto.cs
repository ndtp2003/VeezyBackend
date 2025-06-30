namespace TicketService.Application.DTOs.Responses;

public class QrCodeDetailResponseDto
{
    public string IssuedId { get; set; } = null!;
    public string QrCode { get; set; } = null!;
    public string TicketId { get; set; } = null!;
    public string EventId { get; set; } = null!;
    public bool IsCheckedIn { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public string? CheckedInBy { get; set; }
    public string? CheckerName { get; set; }
    public string? TicketName { get; set; }
    public string? EventName { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerName { get; set; }
    public string Status { get; set; } = null!; // "Checked In", "Not Checked In", "Not Found"
    public string Message { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public string? QrCodeUrl { get; set; }
} 