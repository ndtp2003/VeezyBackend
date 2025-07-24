using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;

namespace Data.Mongo.Entities
{
    public class NotificationBatch
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public string BatchId { get; set; } = null!;

        [BsonElement("status")]
        [BsonRepresentation(BsonType.String)]
        public NotificationBatchStatus Status { get; set; }

        [BsonElement("totalUsers")]
        public int TotalUsers { get; set; }

        [BsonElement("processedUsers")]
        public int ProcessedUsers { get; set; }

        [BsonElement("failedUsers")]
        public int FailedUsers { get; set; }

        [BsonElement("batchSize")]
        public int BatchSize { get; set; }

        [BsonElement("notificationType")]
        [BsonRepresentation(BsonType.String)]
        public NotificationType NotificationType { get; set; }

        [BsonElement("title")]
        public string Title { get; set; } = null!;

        [BsonElement("message")]
        public string Message { get; set; } = null!;

        [BsonElement("redirectUrl")]
        [BsonIgnoreIfNull]
        public string? RedirectUrl { get; set; }

        [BsonElement("customNotifications")]
        [BsonIgnoreIfNull]
        public List<CustomNotification>? CustomNotifications { get; set; }

        [BsonElement("senderId")]
        [BsonIgnoreIfNull]
        public string? SenderId { get; set; }

        [BsonElement("senderName")]
        [BsonIgnoreIfNull]
        public string? SenderName { get; set; }

        [BsonElement("userIds")]
        [BsonIgnoreIfNull]
        public List<string>? UserIds { get; set; }

        [BsonElement("sendEmail")]
        [BsonDefaultValue(false)]
        public bool SendEmail { get; set; } = false;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; }

        [BsonElement("error")]
        [BsonIgnoreIfNull]
        public string? Error { get; set; }
    }

    public class CustomNotification
    {
        [BsonElement("userId")]
        public string UserId { get; set; } = null!;

        [BsonElement("title")]
        public string Title { get; set; } = null!;

        [BsonElement("message")]
        public string Message { get; set; } = null!;
    }

    public enum NotificationBatchStatus
    {
        Queued = 0,
        Processing = 1,
        Completed = 2,
        Failed = 3
    }
} 