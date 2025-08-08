using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class FaceLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid FaceLogId { get; set; }

        [BsonElement("userId")]
        [BsonRepresentation(BsonType.String)]
        public Guid UserId { get; set; }

        [BsonElement("eventId")]
        [BsonRepresentation(BsonType.String)]
        public Guid EventId { get; set; }

        [BsonElement("orderId")]
        public string? OrderId { get; set; }

        [BsonElement("faceEmbedding")]
        [BsonIgnoreIfNull]
        public float[]? FaceEmbedding { get; set; }

        [BsonElement("isCheckin")]
        public bool IsCheckin { get; set; } = false;

    }
}
