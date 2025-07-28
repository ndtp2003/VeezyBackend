namespace EventService.Application.DTOs.Responses
{
    public class SearchResultDto
    {
        public string Id { get; set; } = null!;
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Type { get; set; } = null!; // "event" or "news"
        public string ImageUrl { get; set; } = null!;
        public DateTime Date { get; set; }
    }
} 