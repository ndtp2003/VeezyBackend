using System;

namespace TicketService.Application.DTOs.Requests
{
    public class TicketSearchCriteria
    {
        public string SearchTerm { get; set; }
        public string EventId { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public bool? IsAvailable { get; set; }
        public bool? IsTransferable { get; set; }
        public string Status { get; set; }
    }
} 