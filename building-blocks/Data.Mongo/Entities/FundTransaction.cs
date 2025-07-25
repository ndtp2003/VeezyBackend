using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class FundTransaction
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid TransactionId { get; set; }

        [BsonElement("eventId")]
        [BsonRepresentation(BsonType.String)]
        public Guid EventId { get; set; }

        [BsonElement("orderId")]
        [BsonIgnoreIfNull]
        public string? OrderId { get; set; }

        [BsonElement("transactionType")]
        [BsonRepresentation(BsonType.String)]
        public TransactionType TransactionType { get; set; }

        [BsonElement("amount")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Amount { get; set; }

        [BsonElement("transactionDescription")]
        public string TransactionDescription { get; set; } = null!;

        [BsonElement("relatedEntityType")]
        [BsonRepresentation(BsonType.String)]
        public TransactionRelatedEntityType RelatedEntityType { get; set; }

        [BsonElement("relatedEntityId")]
        [BsonIgnoreIfNull]
        public string? RelatedEntityId { get; set; }

        [BsonElement("transactionStatus")]
        [BsonRepresentation(BsonType.String)]
        public TransactionStatus TransactionStatus { get; set; }

        [BsonElement("initiatedBy")]
        [BsonRepresentation(BsonType.String)]
        public Guid InitiatedBy { get; set; } // User ID who initiated this transaction

        [BsonElement("processedBy")]
        //[BsonRepresentation(BsonType.String)]
        [BsonIgnoreIfNull]
        public string? ProcessedBy { get; set; } // Admin User ID who processed this transaction (for withdrawals)

        [BsonElement("notes")]
        [BsonIgnoreIfNull]
        public string? Notes { get; set; } // Additional notes for the transaction

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("processedAt")]
        [BsonIgnoreIfNull]
        public DateTime? ProcessedAt { get; set; } // When the transaction was processed (for withdrawals)

        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime? GetProcessedAtInVietnamTime() => ProcessedAt.HasValue ? TimeUtils.ConvertToVietnamTime(ProcessedAt.Value) : null;
    }
}
