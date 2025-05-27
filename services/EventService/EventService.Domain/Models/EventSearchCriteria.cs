namespace EventService.Domain.Models
{
    public class EventSearchCriteria
    {
        public string? SearchTerm { get; set; }
        public List<string>? Tags { get; set; }
        public string? Location { get; set; }
        public DateTime? StartFrom { get; set; }
        public DateTime? StartTo { get; set; }
        public List<string>? CategoryIds { get; set; }
        public bool? IsApproved { get; set; }
        public bool? IsActive { get; set; }
        public bool OnlyUpcoming { get; set; } = true;
    }
} 