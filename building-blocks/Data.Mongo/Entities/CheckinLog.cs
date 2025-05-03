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
        public Guid CheckinLogId { get; set; }

        [BsonElement("ticketIssuedId")]
        public string TicketIssuedId { get; set; } = null!;

        [BsonElement("checkInMethod")]
        [BsonRepresentation(BsonType.String)]
        public CheckInMethod CheckInMethod { get; set; }  // Enum

        [BsonElement("checkinAt")]
        public DateTime CheckinAt { get; set; }

        [BsonElement("checkinBy")]
        public string CheckinBy { get; set; } = null!;

        public DateTime GetCheckinAtVietnamTime() => TimeUtils.ConvertToVietnamTime(CheckinAt);
    }
}
