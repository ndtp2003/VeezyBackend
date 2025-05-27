using MongoDB.Bson.Serialization.Attributes;

namespace Data.Mongo.Entities
{
    public class TicketOrderItem
    {
        [BsonElement("ticketId")]
        public string TicketId { get; set; } = null!;

        [BsonElement("ticketName")]
        public string TicketName { get; set; } = null!;

        [BsonElement("quantity")]
        public int Quantity { get; set; }

        [BsonElement("pricePerTicket")]
        [BsonRepresentation(MongoDB.Bson.BsonType.Decimal128)]
        public decimal PricePerTicket { get; set; }

        [BsonElement("subtotal")]
        [BsonRepresentation(MongoDB.Bson.BsonType.Decimal128)]
        public decimal Subtotal { get; set; }
    }
}
