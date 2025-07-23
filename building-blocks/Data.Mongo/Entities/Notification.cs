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

        [BsonElement("notificationTitle")]
        public string NotificationTitle { get; set; } = null!;

        [BsonElement("notificationMessage")]
        public string NotificationMessage { get; set; } = null!;

        [BsonElement("notificationType")]
        [BsonRepresentation(BsonType.String)]
        public NotificationType NotificationType { get; set; }

        [BsonElement("isRead")]
        public bool IsRead { get; set; }

        [BsonElement("redirectUrl")]
        [BsonIgnoreIfNull]
        public string? RedirectUrl { get; set; }

        [BsonElement("username")]
        [BsonIgnoreIfNull]
        public string? Username { get; set; }

        [BsonElement("senderId")]
        [BsonIgnoreIfNull]
        public string? SenderId { get; set; }

        [BsonElement("senderName")]
        [BsonIgnoreIfNull]
        public string? SenderName { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("readAt")]
        [BsonIgnoreIfNull]
        public DateTime? ReadAt { get; set; }

        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime? GetReadAtInVietnamTime() => ReadAt.HasValue ? TimeUtils.ConvertToVietnamTime(ReadAt.Value) : null;
    }
}
