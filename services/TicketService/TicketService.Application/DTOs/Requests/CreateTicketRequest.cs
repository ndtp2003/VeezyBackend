using System;
using System.ComponentModel.DataAnnotations;

namespace TicketService.Application.DTOs.Requests
{
    public class CreateTicketRequest
    {
        [Required]
        public string EventId { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        public string Description { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        public DateTime? SaleStartTime { get; set; }
        public DateTime? SaleEndTime { get; set; }
        public int? MaxTicketsPerOrder { get; set; }
        //public bool IsTransferable { get; set; }
        //public string? ImageUrl { get; set; }
    }
} 