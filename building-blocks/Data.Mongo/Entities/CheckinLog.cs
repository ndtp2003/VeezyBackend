using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class CheckInLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid CheckInLogId { get; set; }

        [BsonElement("ticketIssuedId")]
        public string TicketIssuedId { get; set; } = null!;

        [BsonElement("checkInMethod")]
        [BsonRepresentation(BsonType.String)]
        public CheckInMethod CheckInMethod { get; set; }  // Enum

        [BsonElement("checkInAt")]
        public DateTime CheckInAt { get; set; }

        [BsonElement("checkInBy")]
        public string CheckInBy { get; set; } = null!;

        public DateTime GetCheckinAtVietnamTime() => TimeUtils.ConvertToVietnamTime(CheckInAt);
    }
}
