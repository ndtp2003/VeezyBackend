using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EventService.Application.DTOs.Responses
{
    public class NewsResponseDto
    {
        public Guid NewsId { get; set; }
        public string? EventId { get; set; }
        public string? EventName { get; set; }
        public string NewsDescription { get; set; } = null!;
        public string NewsTitle { get; set; } = null!;
        public string NewsContent { get; set; } = null!;
        public string AuthorId { get; set; } = null!;
        public string? AuthorName { get; set; } = null!; // For mobile response, to include author's name
        public string? ImageUrl { get; set; } = null!;
        public bool Status { get; set; } // true = visible, false = hidden
        public string IsApprove { get; set; } = null!; // Approved, Pending, Rejected
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? RejectionReason { get; set; }
    }
}
