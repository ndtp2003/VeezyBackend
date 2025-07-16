using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;
using System;

namespace Data.Mongo.Entities
{
    public class Event
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid EventId { get; set; }

        [BsonElement("eventName")]
        public string EventName { get; set; } = null!;

        [BsonElement("eventDescription")]
        public string EventDescription { get; set; } = null!;

        [BsonElement("eventCoverImageUrl")]
        public string EventCoverImageUrl { get; set; } = null!;

        [BsonElement("eventLocation")]
        public string EventLocation { get; set; } = null!;

        // Lưu thời gian theo UTC
        [BsonElement("startAt")]
        public DateTime StartAt { get; set; }

        // Lưu thời gian theo UTC
        [BsonElement("endAt")]
        public DateTime EndAt { get; set; }

        [BsonElement("tags")]
        public List<string> Tags { get; set; } = new();

        [BsonElement("categoryId")]
        public List<string> CategoryIds { get; set; } = new();

        [BsonElement("contents")]
        public List<EventContent> Contents { get; set; } = new();

        [BsonElement("isApproved")]
        [BsonRepresentation(BsonType.String)]
        public EventTime IsApproved { get; set; }

        [BsonElement("approvedBy")]
        [BsonIgnoreIfNull]
        public string? ApprovedBy { get; set; }

        [BsonElement("approvedAt")]
        [BsonIgnoreIfNull]
        public DateTime? ApprovedAt { get; set; }

        [BsonElement("rejectionReason")]
        [BsonIgnoreIfNull]
        public string? RejectionReason { get; set; }

        [BsonElement("isActive")]
        public bool IsActive { get; set; }

        [BsonElement("isCancelled")]
        public bool IsCancelled { get; set; }

        [BsonElement("createdBy")]
        public string CreatedBy { get; set; } = null!;

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("bankAccount")]
        [BsonIgnoreIfNull] // Nếu null thì sẽ không lưu vào MongoDB
        public string? BankAccount { get; set; }

        [BsonElement("bankAccountName")]
        [BsonIgnoreIfNull] // Nếu null thì sẽ không lưu vào MongoDB  
        public string? BankAccountName { get; set; }

        [BsonElement("bankName")]
        [BsonIgnoreIfNull] // Nếu null thì sẽ không lưu vào MongoDB
        public string? BankName { get; set; }

        [BsonElement("soldTicketsCount")]
        public int SoldTicketsCount { get; set; } = 0;

        // Phương thức lấy giờ bắt đầu theo múi giờ Việt Nam (UTC+7)
        public DateTime GetStartAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(StartAt);
        }

        // Phương thức lấy giờ kết thúc theo múi giờ Việt Nam (UTC+7)
        public DateTime GetEndAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(EndAt);
        }

        // Phương thức lấy giờ tạo sự kiện theo múi giờ Việt Nam (UTC+7)
        public DateTime GetCreatedAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(CreatedAt);
        }

        // Phương thức lấy giờ phê duyệt theo múi giờ Việt Nam (UTC+7)
        public DateTime? GetApprovedAtInVietnamTime()
        {
            return ApprovedAt.HasValue ? TimeUtils.ConvertToVietnamTime(ApprovedAt.Value) : null;
        }

        // Validate contents
        public bool ValidateContents()
        {
            if (Contents.Count > 5)
                return false;

            var positions = Contents.Select(c => c.Position).ToList();
            return positions.Distinct().Count() == positions.Count &&
                   positions.All(p => p >= 1 && p <= 5);
        }

        public bool ValidateDateTime()
        {
            // EndAt phải >= StartAt và >= thời điểm hiện tại
            return EndAt >= StartAt && EndAt >= DateTime.UtcNow;
        }

        // Method to check if event has complete bank account information
        public bool HasCompleteBankInfo()
        {
            return !string.IsNullOrWhiteSpace(BankAccount) && 
                   !string.IsNullOrWhiteSpace(BankAccountName) && 
                   !string.IsNullOrWhiteSpace(BankName);
        }

        // Method to check if event has any bank info (for backward compatibility)
        public bool HasAnyBankInfo()
        {
            return !string.IsNullOrWhiteSpace(BankAccount) || 
                   !string.IsNullOrWhiteSpace(BankAccountName) || 
                   !string.IsNullOrWhiteSpace(BankName);
        }

        // Method to check if event can sell paid tickets
        public bool CanSellPaidTickets()
        {
            return HasCompleteBankInfo();
        }

        // Method to get missing bank info fields
        public List<string> GetMissingBankInfoFields()
        {
            var missingFields = new List<string>();
            if (string.IsNullOrWhiteSpace(BankAccount)) missingFields.Add("Bank Account Number");
            if (string.IsNullOrWhiteSpace(BankAccountName)) missingFields.Add("Bank Account Name");
            if (string.IsNullOrWhiteSpace(BankName)) missingFields.Add("Bank Name");
            return missingFields;
        }

    }
}
