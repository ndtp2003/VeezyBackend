using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class Payment
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid PaymentId { get; set; }

        [BsonElement("orderId")]
        public string OrderId { get; set; } = null!;

        [BsonElement("amount")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Amount { get; set; }

        [BsonElement("paymentMethod")]
        [BsonRepresentation(BsonType.String)]
        public PaymentMethod PaymentMethod { get; set; } // enum

        [BsonElement("paymentStatus")]
        [BsonRepresentation(BsonType.String)]
        public PaymentStatus PaymentStatus { get; set; } // enum

        [BsonElement("transactionCode")]
        public string TransactionCode { get; set; } = null!;

        [BsonElement("paidAt")]
        [BsonIgnoreIfNull]
        public DateTime? PaidAt { get; set; }

        public DateTime? GetPaidAtInVietnamTime() => PaidAt.HasValue ? TimeUtils.ConvertToVietnamTime(PaidAt.Value) : null;
    }
}
