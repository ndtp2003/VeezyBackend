using System;

namespace FeedbackService.Domain.Models
{
    public class ReportFilterModel
    {
        public string? SearchTerm { get; set; }
        public string? TargetId { get; set; }
        public int? TargetType { get; set; } // 0=News, 1=Event, 2=EventManager, 3=Comment
        public string? ReporterId { get; set; }
        public string? Reason { get; set; }
        public int? Status { get; set; } // 0=Pending, 1=Resolved, 2=Rejected
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;
    }
} 