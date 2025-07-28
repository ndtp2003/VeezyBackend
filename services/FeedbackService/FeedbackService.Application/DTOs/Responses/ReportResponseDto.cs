using Data.Mongo.Entities;
using SharedPref.Enums;

namespace FeedbackService.Application.DTOs.Responses
{
    public class ReportResponseDto
    {
        public Guid ReportId { get; set; }
        public string TargetId { get; set; } = null!;
        public string? TargetName { get; set; }
        public SharedPref.Enums.ReportTargetType TargetType { get; set; }
        public string ReporterId { get; set; } = null!;
        public string? ReporterName { get; set; }
        public string Reason { get; set; } = null!;
        public string? Description { get; set; }
        public SharedPref.Enums.ReportStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? Note { get; set; }
    }
} 