using SharedPref.Utils;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace Data.Mongo.Entities
{
    public class Event
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid EventId { get; set; }

        [BsonElement("name")]
        public string Name { get; set; } = null!;

        [BsonElement("description")]
        public string Description { get; set; } = null!;

        [BsonElement("coverImageUrl")]
        public string CoverImageUrl { get; set; } = null!;

        [BsonElement("location")]
        public string Location { get; set; } = null!;

        // Lưu thời gian theo UTC
        [BsonElement("startAt")]
        public DateTime StartAt { get; set; }

        // Lưu thời gian theo UTC
        [BsonElement("endAt")]
        public DateTime EndAt { get; set; }

        [BsonElement("tags")]
        public List<string> Tags { get; set; } = new();

        [BsonElement("categoryId")]
        public string CategoryId { get; set; } = null!;

        [BsonElement("isApproved")]
        public bool IsApproved { get; set; }

        [BsonElement("isActive")]
        public bool IsActive { get; set; }

        [BsonElement("isCancelled")]
        public bool IsCancelled { get; set; }

        [BsonElement("createdBy")]
        public string CreatedBy { get; set; } = null!;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("bankAccount")]
        [BsonIgnoreIfNull] // Nếu null thì sẽ không lưu vào MongoDB
        public string? BankAccount { get; set; }

        // Phương thức lấy giờ bắt đầu theo múi giờ Việt Nam (UTC+7)
        public DateTime GetStartAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(StartAt);
        }

        // Phương thức lấy giờ kết thúc theo múi giờ Việt Nam (UTC+7)
        public DateTime GetEndAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(EndAt);
        }

        // Phương thức lấy giờ tạo sự kiện theo múi giờ Việt Nam (UTC+7)
        public DateTime GetCreatedAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(CreatedAt);
        }
    }
}
