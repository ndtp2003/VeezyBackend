using Data.Mongo.Entities;

namespace EventService.Application.DTOs.Responses
{
    public class NewsReportResponseDto
    {
        public Guid ReportId { get; set; }
        public string NewsId { get; set; } = null!;
        public string ReporterId { get; set; } = null!;
        public string Reason { get; set; } = null!;
        public string? Description { get; set; }
        public ReportStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
} 