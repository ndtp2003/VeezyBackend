using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class TicketOrder
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public string OrderId { get; set; } = null!;

        [BsonElement("customerId")]
        public string CustomerId { get; set; } = null!;

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("items")]
        public List<TicketOrderItem> Items { get; set; } = new();

        [BsonElement("discountCode")]
        [BsonIgnoreIfNull]
        public string? DiscountCode { get; set; }

        [BsonElement("holdUntil")]
        public DateTime HoldUntil { get; set; }

        [BsonElement("totalAmount")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TotalAmount { get; set; }

        [BsonElement("orderStatus")]
        [BsonRepresentation(BsonType.String)]
        public TicketOrderStatus OrderStatus { get; set; }  // Enum

        [BsonElement("paidAt")]
        [BsonIgnoreIfNull]
        public DateTime? PaidAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        [BsonIgnoreIfNull]
        public DateTime? UpdatedAt { get; set; }

        [BsonElement("failureReason")]
        [BsonIgnoreIfNull]
        public string? FailureReason { get; set; }

        public DateTime GetHoldUntilInVietnamTime() => TimeUtils.ConvertToVietnamTime(HoldUntil);
        public DateTime? GetPaidAtInVietnamTime() => PaidAt.HasValue ? TimeUtils.ConvertToVietnamTime(PaidAt.Value) : null;
        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime? GetUpdatedAtInVietnamTime() => UpdatedAt.HasValue ? TimeUtils.ConvertToVietnamTime(UpdatedAt.Value) : null;
    }
}
