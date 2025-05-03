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

        [BsonElement("status")]
        public bool Status { get; set; }


        [BsonElement("sentAt")]
        [BsonIgnoreIfNull]
        public DateTime? SentAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        public DateTime GetCreatedAtVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime? GetSentAtVietnamTime() => SentAt.HasValue ? TimeUtils.ConvertToVietnamTime(SentAt.Value) : null;
    }
}
