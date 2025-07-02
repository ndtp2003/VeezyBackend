using System;

namespace TicketService.Application.DTOs.Responses
{
    public class TicketResponse
    {
        public Guid TicketId { get; set; }
        public string EventId { get; set; }
        public string? TicketName { get; set; }
        public string? TicketDescription { get; set; }
        public decimal TicketPrice { get; set; }
        public int QuantityAvailable { get; set; }
        public int QuantitySold { get; set; }
        public int? MaxTicketsPerOrder { get; set; }
        public DateTime StartSellAt { get; set; }
        public DateTime EndSellAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
} 