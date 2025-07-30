using System;
using SharedPref.Enums;

namespace TicketService.Application.DTOs.Requests
{
    public class OrderFilterDto
    {
        public string? SearchTerm { get; set; }
        public string? CustomerId { get; set; }
        public string? EventId { get; set; }
        public TicketOrderStatus? OrderStatus { get; set; }
        public decimal? MinAmount { get; set; }
        public decimal? MaxAmount { get; set; }
        public string? DiscountCode { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;
    }
} 