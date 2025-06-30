namespace TicketService.Application.DTOs.Responses;

public class CheckInDetailResponse
{
    public string IssuedId { get; set; } = null!;
    public Guid CheckInLogId { get; set; }
    public string QrCode { get; set; } = null!;
    public DateTime? CheckedInAt { get; set; }
    public string? CheckerNameBy { get; set; }
    public string? TicketName { get; set; }
    public string? CustomerName { get; set; }
} 