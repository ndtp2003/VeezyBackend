using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class Notification
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid NotificationId { get; set; }

        [BsonElement("userId")]
        public string UserId { get; set; } = null!;

        [BsonElement("title")]
        public string Title { get; set; } = null!;

        [BsonElement("message")]
        public string Message { get; set; } = null!;

        [BsonElement("type")]
        [BsonRepresentation(BsonType.String)]
        public NotificationType Type { get; set; }

        [BsonElement("isRead")]
        public bool IsRead { get; set; }

        [BsonElement("redirectUrl")]
        [BsonIgnoreIfNull]
        public string? RedirectUrl { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        public DateTime GetCreatedAtVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
    }
}
