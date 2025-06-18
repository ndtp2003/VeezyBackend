using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class EventCollaborator
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid ECId { get; set; }

        [BsonElement("eventId")]
        public List<string> EventId { get; set; } = new();

        [BsonElement("accountId")]
        public string AccountId { get; set; } = null!;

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
