using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;

namespace EventService.Application.DTOs.Requests
{
    public class CreateNewsDto
    {
        public string? EventId { get; set; }
        public string NewsDescription { get; set; } = null!;
        public string NewsTitle { get; set; } = null!;
        public string NewsContent { get; set; } = null!;
        public string AuthorId { get; set; } = null!;
        public string? ImageUrl { get; set; } = null!;
        public bool Status { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
