using System.ComponentModel.DataAnnotations;

namespace EventService.Application.DTOs
{
    public class UpdateEventDto
    {
        [Required]
        public string EventName { get; set; }
        
        [Required]
        public string EventDescription { get; set; }
        
        [Required]
        public DateTime StartAt { get; set; }
        
        [Required]
        public DateTime EndAt { get; set; }
        
        [Required]
        public string EventLocation { get; set; }
        
        public string? EventCoverImageUrl { get; set; }
        
        [Required]
        public List<string> CategoryIds { get; set; }
        
        public List<string>? Tags { get; set; }
        
        public List<EventContentDto>? Contents { get; set; }
        
        public string? BankAccount { get; set; }
    }
} 