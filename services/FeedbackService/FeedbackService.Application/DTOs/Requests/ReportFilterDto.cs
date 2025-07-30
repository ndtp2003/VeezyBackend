using System;
using SharedPref.Enums;

namespace FeedbackService.Application.DTOs.Requests
{
    public class ReportFilterDto
    {
        public string? SearchTerm { get; set; }
        public string? TargetId { get; set; }
        public ReportTargetType? TargetType { get; set; }
        public string? ReporterId { get; set; }
        public string? Reason { get; set; }
        public ReportStatus? Status { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? SortBy { get; set; }
        public bool SortDescending { get; set; } = true;
    }
} 