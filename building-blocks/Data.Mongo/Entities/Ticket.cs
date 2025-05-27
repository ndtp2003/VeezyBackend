using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Utils;
using System;

namespace Data.Mongo.Entities
{
    public class Ticket
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid TicketId { get; set; }

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("ticketName")]
        public string TicketName { get; set; } = null!;

        [BsonElement("ticketDescription")]
        public string TicketDescription { get; set; } = null!;

        [BsonElement("ticketPrice")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TicketPrice { get; set; }

        [BsonElement("quantityAvailable")]
        public int QuantityAvailable { get; set; }

        [BsonElement("quantitySold")]
        public int QuantitySold { get; set; }

        [BsonElement("maxTicketsPerOrder")]
        public int? MaxTicketsPerOrder { get; set; }

        [BsonElement("startSellAt")]
        public DateTime StartSellAt { get; set; }

        [BsonElement("endSellAt")]
        public DateTime EndSellAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime? UpdatedAt { get; set; }

        [BsonElement("status")]
        public bool Status { get; set; } = true;

        public DateTime GetStartSellAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(StartSellAt);
        public DateTime GetEndSellAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(EndSellAt);
        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
    }
}
