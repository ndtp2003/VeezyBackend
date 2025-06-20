using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class EmailLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid EmailLogId { get; set; }

        [BsonElement("toEmail")]
        public string ToEmail { get; set; } = null!;

        [BsonElement("subject")]
        public string Subject { get; set; } = null!;

        [BsonElement("type")]
        public string Type { get; set; } = null!;

        [BsonElement("relatedId")]
        public string? RelatedId { get; set; }

        [BsonElement("emailStatus")]
        public bool EmailStatus { get; set; }

        // ✅ NEW: Lưu content của email đã gửi
        [BsonElement("content")]
        public string? Content { get; set; }

        // ✅ NEW: ID của người gửi email (Event Manager, Admin, etc.)
        [BsonElement("senderAccountId")]
        public string? SenderAccountId { get; set; }

        // ✅ NEW: Event ID nếu email liên quan đến event cụ thể
        [BsonElement("eventId")]
        public string? EventId { get; set; }

        // ✅ NEW: Batch ID để group emails được gửi cùng lúc
        [BsonElement("batchId")]
        public string? BatchId { get; set; }

        [BsonElement("sentAt")]
        [BsonIgnoreIfNull]
        public DateTime? SentAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime? GetSentAtInVietnamTime() => SentAt.HasValue ? TimeUtils.ConvertToVietnamTime(SentAt.Value) : null;
    }
}
