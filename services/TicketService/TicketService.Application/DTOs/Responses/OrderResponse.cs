using SharedPref.Enums;

namespace TicketService.Application.DTOs.Responses;

public class OrderResponse
{
    public string OrderId { get; set; } = null!;
    public string CustomerId { get; set; } = null!;
    public string CustomerName { get; set; } = null!;
    public string EventId { get; set; } = null!;
    public string EventName { get; set; } = null!;
    public List<OrderItemResponse> Items { get; set; } = new();
    public string? DiscountCode { get; set; }
    public DateTime HoldUntil { get; set; }
    public decimal TotalAmount { get; set; }
    public TicketOrderStatus OrderStatus { get; set; }
    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class OrderItemResponse
{
    public string TicketId { get; set; } = null!;
    public string TicketName { get; set; } = null!;
    public decimal PricePerTicket { get; set; }
    public int Quantity { get; set; }
    public decimal Subtotal { get; set; }
} 