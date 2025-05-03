using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class ChatRoom
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid ChatRoomId { get; set; }

        [BsonElement("eventId")]
        public string? EventId { get; set; }

        [BsonElement("customerId")]
        public string CustomerId { get; set; } = null!;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }
        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
    }
}
