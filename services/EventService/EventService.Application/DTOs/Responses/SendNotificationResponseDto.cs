namespace EventService.Application.DTOs.Responses;

public class SendNotificationResponseDto
{
    public string BatchId { get; set; } = null!;
    public int TotalSent { get; set; }
    public int Failed { get; set; }
    public DateTime SentAt { get; set; }
    public string Message { get; set; } = null!;
} 