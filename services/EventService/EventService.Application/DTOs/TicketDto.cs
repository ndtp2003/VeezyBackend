namespace EventService.Application.DTOs
{
    public class TicketDto
    {
        public Guid TicketId { get; set; }
        public Guid EventId { get; set; }
        public string Type { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string Status { get; set; }
    }
} 