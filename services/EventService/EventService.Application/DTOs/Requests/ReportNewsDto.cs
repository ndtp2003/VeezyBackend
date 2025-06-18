using System.ComponentModel.DataAnnotations;

namespace EventService.Application.DTOs.Requests
{
    public class ReportNewsDto
    {
        [Required]
        public string Reason { get; set; } = null!;

        public string? Description { get; set; }
    }
} 