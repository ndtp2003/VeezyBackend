using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventService.Application.DTOs.Requests
{
    public class UpdateNewsDto
    {
        public string? EventId { get; set; }
        [Required]
        public string NewsDescription { get; set; } = null!;
        [Required]
        public string NewsTitle { get; set; } = null!;
        [Required]
        public string NewsContent { get; set; } = null!;
        [Required]
        public string AuthorId { get; set; } = null!;
        public string? ImageUrl { get; set; }
        [Required]
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
