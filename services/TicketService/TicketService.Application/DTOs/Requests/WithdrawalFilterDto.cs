using System;

namespace TicketService.Application.DTOs.Requests
{
    public class WithdrawalFilterDto
    {
        public string? SearchTerm { get; set; }
        public decimal? MinAmount { get; set; }
        public decimal? MaxAmount { get; set; }
        public string? TransactionStatus { get; set; } // Pending, Processing, Paid, Rejected
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;
    }
} 