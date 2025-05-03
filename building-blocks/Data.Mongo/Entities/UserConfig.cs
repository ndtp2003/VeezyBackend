using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class UserConfig
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid UserConfigId { get; set; }

        [BsonElement("userId")]
        public string UserId { get; set; } = null!;

        [BsonElement("language")]
        public string Language { get; set; } = null!;

        [BsonElement("theme")]
        public string Theme { get; set; } = null!;

        [BsonElement("receiveEmail")]
        public bool ReceiveEmail { get; set; }

        [BsonElement("receiveNotify")]
        public bool ReceiveNotify { get; set; }

        [BsonElement("customOptions")]
        [BsonIgnoreIfNull]
        public BsonDocument? CustomOptions { get; set; }

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; }

        // Phương thức lấy giờ theo múi giờ Việt Nam (UTC+7)
        public DateTime GetUpdatedAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(UpdatedAt);
        }
    }
}
