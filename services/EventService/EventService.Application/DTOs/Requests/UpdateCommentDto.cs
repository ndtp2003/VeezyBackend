using System.ComponentModel.DataAnnotations;

namespace EventService.Application.DTOs.Requests
{
    public class UpdateCommentDto
    {
        [Required]
        public string Content { get; set; } = null!;
    }
} 