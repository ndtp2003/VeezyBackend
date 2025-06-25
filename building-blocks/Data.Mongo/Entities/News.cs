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
        public string? EventId { get; set; }

        [BsonElement("newsDescription")]
        public string NewsDescription { get; set; } = null!;

        [BsonElement("newsTitle")]
        public string NewsTitle { get; set; } = null!;

        [BsonElement("newscontent")]
        public string NewsContent { get; set; } = null!;

        [BsonElement("authorId")]
        public string AuthorId { get; set; } = null!;

        [BsonElement("imageUrl")]
        public string? ImageUrl { get; set; } = null!;

        [BsonElement("status")]
        [BsonRepresentation(BsonType.String)]
        public NewsStatus Status { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; }

        [BsonElement("rejectionReason")]
        public string? RejectionReason { get; set; }

        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime GetUpdatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(UpdatedAt);
    }

    public enum NewsStatus
    {
        Pending,
        Approved,
        Rejected
    }
}
