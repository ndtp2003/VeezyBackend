using System;

namespace EventService.Domain.Models
{
    public class CommentFilterModel
    {
        public string? SearchTerm { get; set; }
        public string? EventId { get; set; }
        public string? UserId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;
    }
} 