namespace EventService.Application.DTOs.Responses
{
    public class CommentResponseDto
    {
        public Guid CommentId { get; set; }
        public string EventId { get; set; } = null!;
        public string? EventName { get; set; }
        public string UserId { get; set; } = null!;
        public string Content { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? AvatarUrl { get; set; }
        public string? FullName { get; set; }
    }
} 