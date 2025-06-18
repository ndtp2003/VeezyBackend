using System.ComponentModel.DataAnnotations;

namespace EventService.Application.DTOs.Requests
{
    public class ReportEventManagerDto
    {
        [Required]
        public string Reason { get; set; } = null!;

        public string? Description { get; set; }
    }
} 