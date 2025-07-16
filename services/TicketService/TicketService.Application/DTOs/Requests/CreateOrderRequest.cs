using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;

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

public class CreateOrderWithFaceRequest
{
    [Required]
    public string EventId { get; set; } = null!;

    [Required]
    public string CustomerId { get; set; } = null!;

    [Required]
    public List<OrderItemRequest> Items { get; set; } = new();

    [Required]
    public IFormFile? FaceImage { get; set; }
    public float[]? FaceEmbedding { get; set; } = null;
    public string? DiscountCode { get; set; }
}

public class FaceLogRequest
{
    [Required]
    public Guid EventId { get; set; }

    [Required]
    public Guid UserId { get; set; }
    public string? OrderId { get; set; }
    public float[]? FaceEmbedding { get; set; }
}

public class OrderItemRequest
{
    [Required]
    public string TicketId { get; set; } = null!;

    [Required]
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
} 