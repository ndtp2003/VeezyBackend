using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class News
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid NewsId { get; set; }

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("description")]
        public string Description { get; set; } = null!;

        [BsonElement("title")]
        public string Title { get; set; } = null!;

        [BsonElement("content")]
        public string Content { get; set; } = null!;

        [BsonElement("authorId")]
        public string AuthorId { get; set; } = null!;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; }

        public DateTime GetCreatedAtVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime GetUpdatedAtVietnamTime() => TimeUtils.ConvertToVietnamTime(UpdatedAt);
    }
}
