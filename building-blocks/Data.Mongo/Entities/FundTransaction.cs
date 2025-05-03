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

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }
        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
    }
}
