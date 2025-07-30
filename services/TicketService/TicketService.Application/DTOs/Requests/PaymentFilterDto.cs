using System;
using SharedPref.Enums;

namespace TicketService.Application.DTOs.Requests
{
    public class PaymentFilterDto
    {
        public string? SearchTerm { get; set; }
        public string? OrderId { get; set; }
        public PaymentMethod? PaymentMethod { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
        public decimal? MinAmount { get; set; }
        public decimal? MaxAmount { get; set; }
        public string? TransactionCode { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;
    }
} 