using SharedPref.Enums;

namespace TicketService.Application.DTOs.Responses;

/// <summary>
/// Response DTO cho BackgroundJob
/// </summary>
public class BackgroundJobResponse
{
    public Guid JobId { get; set; }
    public string JobName { get; set; } = null!;
    public BackgroundJobType JobType { get; set; }
    public string Description { get; set; } = null!;
    public BackgroundJobStatus Status { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public TimeSpan? Duration { get; set; }
    public string? Result { get; set; }
    public int? ProcessedCount { get; set; }
    public int? ErrorCount { get; set; }
    public string? TriggeredBy { get; set; }
    public string? ServerInstance { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Helper properties
    public string FormattedDuration => Duration?.ToString(@"hh\:mm\:ss") ?? "N/A";
    public string StatusText => Status.ToString();
    public string JobTypeText => JobType.ToString();
    public bool IsCompleted => Status == BackgroundJobStatus.Completed;
    public bool IsFailed => Status == BackgroundJobStatus.Failed;
    public bool IsRunning => Status == BackgroundJobStatus.Running;
} 