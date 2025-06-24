using System.ComponentModel.DataAnnotations;

namespace FeedbackService.Application.DTOs.Requests
{
    public class ReportDto
    {
        [Required]
        public string Reason { get; set; } = null!;

        public string? Description { get; set; }
    }
} 