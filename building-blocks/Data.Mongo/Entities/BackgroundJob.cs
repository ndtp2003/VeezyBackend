using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;

namespace Data.Mongo.Entities;

/// <summary>
/// Entity để track tất cả background job activities trong hệ thống
/// </summary>
public class BackgroundJob
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid JobId { get; set; }

    [BsonElement("jobName")]
    public string JobName { get; set; } = null!; // VD: "OrderCleanup", "OnlineStatusCheck"

    [BsonElement("jobType")]
    [BsonRepresentation(BsonType.String)]
    public BackgroundJobType JobType { get; set; } // Scheduled, Manual, Triggered

    [BsonElement("description")]
    public string Description { get; set; } = null!;

    [BsonElement("status")]
    [BsonRepresentation(BsonType.String)]
    public BackgroundJobStatus Status { get; set; } // Running, Completed, Failed, Cancelled

    [BsonElement("startedAt")]
    public DateTime StartedAt { get; set; }

    [BsonElement("completedAt")]
    [BsonIgnoreIfNull]
    public DateTime? CompletedAt { get; set; }

    [BsonElement("duration")]
    [BsonIgnoreIfNull]
    public TimeSpan? Duration { get; set; } // CompletedAt - StartedAt

    [BsonElement("result")]
    [BsonIgnoreIfNull]
    public string? Result { get; set; } // Success message hoặc error details

    [BsonElement("processedCount")]
    [BsonIgnoreIfNull]
    public int? ProcessedCount { get; set; } // Số items đã xử lý (VD: số orders cleaned up)

    [BsonElement("errorCount")]
    [BsonIgnoreIfNull]
    public int? ErrorCount { get; set; } // Số lỗi gặp phải

    [BsonElement("metadata")]
    [BsonIgnoreIfNull]
    public Dictionary<string, object>? Metadata { get; set; } // Additional data

    [BsonElement("triggeredBy")]
    [BsonIgnoreIfNull]
    public string? TriggeredBy { get; set; } // User ID nếu manual, "System" nếu scheduled

    [BsonElement("serverInstance")]
    [BsonIgnoreIfNull]
    public string? ServerInstance { get; set; } // Machine name hoặc instance ID

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("updatedAt")]
    public DateTime UpdatedAt { get; set; }

    // Helper methods
    public void MarkAsCompleted(bool success, string? result = null, int? processedCount = null)
    {
        Status = success ? BackgroundJobStatus.Completed : BackgroundJobStatus.Failed;
        CompletedAt = DateTime.UtcNow;
        Duration = CompletedAt - StartedAt;
        Result = result;
        ProcessedCount = processedCount;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkAsFailed(string errorMessage, int? errorCount = null)
    {
        Status = BackgroundJobStatus.Failed;
        CompletedAt = DateTime.UtcNow;
        Duration = CompletedAt - StartedAt;
        Result = errorMessage;
        ErrorCount = errorCount;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateProgress(int processedCount, string? statusMessage = null)
    {
        ProcessedCount = processedCount;
        if (!string.IsNullOrEmpty(statusMessage))
            Result = statusMessage;
        UpdatedAt = DateTime.UtcNow;
    }
}
