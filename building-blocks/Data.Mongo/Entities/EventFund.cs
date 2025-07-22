using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class EventFund
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid FundId { get; set; }

        [BsonElement("eventId")]
        [BsonRepresentation(BsonType.String)]
        public Guid EventId { get; set; }

        [BsonElement("eventManagerId")]
        [BsonRepresentation(BsonType.String)]
        public Guid EventManagerId { get; set; }

        [BsonElement("totalRevenue")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TotalRevenue { get; set; } // Total money from ticket sales

        [BsonElement("totalWithdrawn")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal TotalWithdrawn { get; set; } // Tổng tiền đã rút thành công

        [BsonElement("availableBalance")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal AvailableBalance { get; set; } // Số dư khả dụng thực sự (TotalRevenue - TotalWithdrawn - PendingWithdrawalAmount)

        [BsonElement("pendingWithdrawalAmount")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal PendingWithdrawalAmount { get; set; } // Tổng số tiền đang chờ rút (locked)

        [BsonElement("platformFeeRate")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal PlatformFeeRate { get; set; } // Platform fee percentage (e.g., 0.05 for 5%)

        [BsonElement("platformFeePaid")]
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal PlatformFeePaid { get; set; } // Total platform fee paid

        [BsonElement("fundStatus")]
        [BsonRepresentation(BsonType.String)]
        public FundStatus FundStatus { get; set; }

        [BsonElement("isWithdrawalEnabled")]
        public bool IsWithdrawalEnabled { get; set; } // Enable withdrawal after event ends

        [BsonElement("withdrawalRequestedAt")]
        [BsonIgnoreIfNull]
        public DateTime? WithdrawalRequestedAt { get; set; }

        [BsonElement("lastWithdrawalAt")]
        [BsonIgnoreIfNull]
        public DateTime? LastWithdrawalAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; }

        // Helper methods
        public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime GetUpdatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(UpdatedAt);
        public DateTime? GetWithdrawalRequestedAtInVietnamTime() => WithdrawalRequestedAt.HasValue ? TimeUtils.ConvertToVietnamTime(WithdrawalRequestedAt.Value) : null;
        public DateTime? GetLastWithdrawalAtInVietnamTime() => LastWithdrawalAt.HasValue ? TimeUtils.ConvertToVietnamTime(LastWithdrawalAt.Value) : null;

        // Business logic methods
        public decimal CalculateNetRevenue()
        {
            return TotalRevenue - (TotalRevenue * PlatformFeeRate);
        }

        public decimal CalculateAvailableForWithdrawal()
        {
            return CalculateNetRevenue() - TotalWithdrawn;
        }

        public bool CanRequestWithdrawal()
        {
            return IsWithdrawalEnabled && CalculateAvailableForWithdrawal() > 0;
        }
    }
} 