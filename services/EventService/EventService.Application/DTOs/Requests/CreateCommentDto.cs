using System.ComponentModel.DataAnnotations;

namespace EventService.Application.DTOs.Requests
{
    public class CreateCommentDto
    {
        [Required]
        public string EventId { get; set; } = null!;

        [Required]
        public string Content { get; set; } = null!;
    }
} 