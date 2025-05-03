using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class TicketIssued
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public string IssuedId { get; set; } = null!;

        [BsonElement("ticketOrderId")]
        public string TicketOrderId { get; set; } = null!;

        [BsonElement("ticketId")]
        public string TicketId { get; set; } = null!;

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("qrCode")]
        public string QrCode { get; set; } = null!;

        [BsonElement("qrCodeUrl")]
        [BsonIgnoreIfNull]
        public string? QrCodeUrl { get; set; } // Link ảnh QR đã upload lên Supabase

        [BsonElement("used")]
        public bool Used { get; set; }

        [BsonElement("checkedInAt")]
        [BsonIgnoreIfNull]
        public DateTime? CheckedInAt { get; set; }

        [BsonElement("checkedInBy")]
        [BsonIgnoreIfNull]
        public string? CheckedInBy { get; set; }

        [BsonElement("faceImageUrl")]
        [BsonIgnoreIfNull]
        public string? FaceImageUrl { get; set; }

        [BsonElement("issuedToEmail")]
        [BsonIgnoreIfNull]
        public string? IssuedToEmail { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        public DateTime? GetCheckedInAtInVietnamTime() => CheckedInAt.HasValue ? TimeUtils.ConvertToVietnamTime(CheckedInAt.Value) : null;
        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
    }
}
