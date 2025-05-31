using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventService.Application.DTOs.Responses
{
    public class NewsResponseHomeDto
    {
        public Guid NewsId { get; set; }
        public string NewsDescription { get; set; } = null!;
        public string NewsTitle { get; set; } = null!;
        public string? ImageUrl { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
