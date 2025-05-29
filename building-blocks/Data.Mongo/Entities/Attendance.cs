using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class Attendance
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid AttendanceId { get; set; }

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("accountId")]
        public string AccountId { get; set; } = null!;

        [BsonElement("role")]
        [BsonRepresentation(BsonType.String)]
        public Role Role { get; set; }

        [BsonElement("joinedAt")]
        [BsonIgnoreIfNull]
        public DateTime? JoinedAt { get; set; }

        [BsonElement("checkedInAt")]
        [BsonIgnoreIfNull]
        public DateTime? CheckedInAt { get; set; }

        public DateTime? GetJoinedAtInVietnamTime() => JoinedAt.HasValue ? TimeUtils.ConvertToVietnamTime(JoinedAt.Value) : null;
        public DateTime? GetCheckedInAtInVietnamTime() => CheckedInAt.HasValue ? TimeUtils.ConvertToVietnamTime(CheckedInAt.Value) : null;
    }
}
