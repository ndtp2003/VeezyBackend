using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class Report
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid ReportId { get; set; }

        [BsonElement("targetId")]
        public string TargetId { get; set; } = null!;

        [BsonElement("targetType")]
        public ReportTargetType TargetType { get; set; }

        [BsonElement("reporterId")]
        public string ReporterId { get; set; } = null!;

        [BsonElement("reason")]
        public string Reason { get; set; } = null!;

        [BsonElement("description")]
        public string? Description { get; set; }

        [BsonElement("status")]
        public ReportStatus Status { get; set; } = ReportStatus.Pending;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime? UpdatedAt { get; set; }

        [BsonElement("note")]
        public string? Note { get; set; }

        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime? GetUpdatedAtInVietnamTime() => UpdatedAt.HasValue ? TimeUtils.ConvertToVietnamTime(UpdatedAt.Value) : null;
    }

    public enum ReportTargetType
    {
        News,
        Event,
        EventManager,
        Comment
    }

    public enum ReportStatus
    {
        Pending,
        UnderReview,
        Resolved,
        Rejected
    }
}
