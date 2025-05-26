namespace TicketService.Application.DTOs.Responses;

public class TicketIssuedResponse
{
    public string IssuedId { get; set; } = null!;
    public string TicketOrderId { get; set; } = null!;
    public string TicketId { get; set; } = null!;
    public string EventId { get; set; } = null!;
    public string QrCode { get; set; } = null!;
    public string? QrCodeUrl { get; set; }
    public bool Used { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public string? CheckedInBy { get; set; }
    public string? FaceImageUrl { get; set; }
    public string? IssuedToEmail { get; set; }
    public DateTime CreatedAt { get; set; }
} 