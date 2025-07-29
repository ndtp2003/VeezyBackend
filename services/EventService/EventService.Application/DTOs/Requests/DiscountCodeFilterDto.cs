using System;
using SharedPref.Enums;

namespace EventService.Application.DTOs.Requests
{
    public class DiscountCodeFilterDto
    {
        public string? SearchTerm { get; set; }
        public string? EventId { get; set; }
        public DiscountType? DiscountType { get; set; }
        public bool? IsExpired { get; set; }
        public bool? IsAvailable { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;
    }
} 