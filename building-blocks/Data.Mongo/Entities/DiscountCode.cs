using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class DisscountCode
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid DiscountId { get; set; }

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("code")]
        public string Code { get; set; } = null!;

        [BsonElement("discountType")]
        [BsonRepresentation(BsonType.String)]
        public DiscountType DiscountType { get; set; }  // Enum

        [BsonElement("value")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Value { get; set; }

        [BsonElement("minimum")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal? Minimum { get; set; }

        [BsonElement("maximum")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal? Maximum { get; set; }

        [BsonElement("maxUsage")]
        public int MaxUsage { get; set; }

        [BsonElement("usedCount")]
        public int UsedCount { get; set; }

        [BsonElement("expiredAt")]
        public DateTime ExpiredAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        // Phương thức lấy thời gian theo giờ Việt Nam (UTC+7)
        public DateTime GetExpiredAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(ExpiredAt);
        }

        // Phương thức lấy thời gian theo giờ Việt Nam (UTC+7)
        public DateTime GetCreatedAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(CreatedAt);
        }
    }
}
