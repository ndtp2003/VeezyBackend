using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;
using System;

namespace Data.Mongo.Entities
{
    public class AdminNotification
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid NotificationId { get; set; }

        [BsonElement("title")]
        public string Title { get; set; } = null!;

        [BsonElement("message")]
        public string Message { get; set; } = null!;

        [BsonElement("type")]
        [BsonRepresentation(BsonType.String)]
        public AdminNotificationType Type { get; set; }

        [BsonElement("targetId")]
        public string? TargetId { get; set; }

        [BsonElement("targetType")]
        public string? TargetType { get; set; }

        [BsonElement("senderId")]
        public string? SenderId { get; set; }

        [BsonElement("isRead")]
        public bool IsRead { get; set; } = false;

        [BsonElement("readAt")]
        [BsonIgnoreIfNull]
        public DateTime? ReadAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; }

        // Phương thức lấy thời gian tạo theo múi giờ Việt Nam (UTC+7)
        public DateTime GetCreatedAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(CreatedAt);
        }

        // Phương thức lấy thời gian cập nhật theo múi giờ Việt Nam (UTC+7)
        public DateTime GetUpdatedAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(UpdatedAt);
        }

        // Phương thức lấy thời gian đọc theo múi giờ Việt Nam (UTC+7)
        public DateTime? GetReadAtInVietnamTime()
        {
            return ReadAt.HasValue ? TimeUtils.ConvertToVietnamTime(ReadAt.Value) : null;
        }
    }

    public enum AdminNotificationType
    {
        NewEvent,
        NewReport,
        NewUser,
        SystemAlert,
        PaymentIssue,
        EventApproval,
        EventRejection,
        UserReport,
        ContentReport,
        Other
    }
} 