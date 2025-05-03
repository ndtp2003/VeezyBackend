using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class FeedBack
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid FeedbackId { get; set; }

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("userId")]
        public string UserId { get; set; } = null!;

        [BsonElement("rating")]
        public int Rating { get; set; }

        [BsonElement("comment")]
        public string? Comment { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }
        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
    }
}
