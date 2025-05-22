namespace TicketService.Application.DTOs.Responses;

public class PaymentResponse
{
    public string OrderId { get; set; } = null!;
    public string QrCode { get; set; } = null!;
    public string QrDataUrl { get; set; } = null!;
    public decimal Amount { get; set; }
    public string AccountNo { get; set; } = null!;
    public string AccountName { get; set; } = null!;
    public string BankName { get; set; } = null!;
    public string AddInfo { get; set; } = null!;
    public DateTime ExpiredAt { get; set; }
} 