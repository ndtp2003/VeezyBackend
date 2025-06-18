using System.ComponentModel.DataAnnotations;

namespace EventService.Application.DTOs.Requests
{
    public class ReportEventDto
    {
        [Required]
        public string Reason { get; set; } = null!;

        public string? Description { get; set; }
    }
} 