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
        public string TicketId { get; set; } = null!;

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("name")]
        public string Name { get; set; } = null!;

        [BsonElement("description")]
        public string Description { get; set; } = null!;

        [BsonElement("price")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Price { get; set; }

        [BsonElement("quantityAvailable")]
        public int QuantityAvailable { get; set; }

        [BsonElement("quantitySold")]
        public int QuantitySold { get; set; }

        [BsonElement("startSellAt")]
        public DateTime StartSellAt { get; set; }

        [BsonElement("endSellAt")]
        public DateTime EndSellAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        public DateTime GetStartSellAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(StartSellAt);
        public DateTime GetEndSellAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(EndSellAt);
        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
    }
}
