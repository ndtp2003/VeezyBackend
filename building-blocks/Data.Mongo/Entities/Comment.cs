using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class Comment
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid CommentId { get; set; }

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("userId")]
        public string UserId { get; set; } = null!;

        [BsonElement("content")]
        public string Content { get; set; } = null!;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime? UpdatedAt { get; set; }

        [BsonElement("isActive")]
        public bool IsActive { get; set; } = true;

        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime? GetUpdatedAtInVietnamTime() => UpdatedAt.HasValue ? TimeUtils.ConvertToVietnamTime(UpdatedAt.Value) : null;
    }
} 