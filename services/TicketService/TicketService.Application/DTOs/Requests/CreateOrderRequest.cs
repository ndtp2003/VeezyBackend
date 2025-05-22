using System.ComponentModel.DataAnnotations;

namespace TicketService.Application.DTOs.Requests;

public class CreateOrderRequest
{
    [Required]
    public string EventId { get; set; } = null!;

    [Required]
    public string CustomerId { get; set; } = null!;

    [Required]
    public List<OrderItemRequest> Items { get; set; } = new();

    public string? DiscountCode { get; set; }
}

public class OrderItemRequest
{
    [Required]
    public string TicketId { get; set; } = null!;

    [Required]
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
} 