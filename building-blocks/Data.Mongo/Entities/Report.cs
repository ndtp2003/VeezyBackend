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

        [BsonElement("reporterId")]
        public string ReporterId { get; set; } = null!;

        [BsonElement("targetType")]
        [BsonRepresentation(BsonType.String)]
        public ReportTargetType TargetType { get; set; }

        [BsonElement("targetId")]
        public string TargetId { get; set; } = null!;

        [BsonElement("reason")]
        public string Reason { get; set; } = null!;

        [BsonElement("reportStatus")]
        [BsonRepresentation(BsonType.String)]
        public ReportStatus ReportStatus { get; set; }

        [BsonElement("handledBy")]
        [BsonIgnoreIfNull]
        public string? HandledBy { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; }

        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime GetUpdatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(UpdatedAt);

    }
}
