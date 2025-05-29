using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class EventManager
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid EMId { get; set; }

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("accountId")]
        public string AccountId { get; set; } = null!;

        [BsonElement("permisson")]
        [BsonRepresentation(BsonType.String)]
        public Permisson Permisson { get; set; }  // Enum

        [BsonElement("addedBy")]
        public string AddedBy { get; set; } = null!;

        [BsonElement("addedAt")]
        public DateTime AddedAt { get; set; }


        // Phương thức lấy thời gian theo giờ Việt Nam (UTC+7)
        public DateTime GetAddedAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(AddedAt);
        }
    }
}
