using Data.Mongo.Entities;

namespace TicketService.Application.DTOs.Responses
{
    public class WithdrawalRequestDto
    {
        public Guid TransactionId { get; set; }
        public Guid EventId { get; set; }
        public string EventName { get; set; } = null!;
        public string BankAccount { get; set; } = null!; // Bank account from Event entity
        public string BankAccountName { get; set; } = null!; // Bank account name from Event entity
        public string BankName { get; set; } = null!; // Bank name from Event entity
        public decimal Amount { get; set; }
        public string TransactionDescription { get; set; } = null!;
        public string TransactionStatus { get; set; } = null!; // Pending, Processing, Paid, Rejected
        public DateTime CreatedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public string InitiatedByAccountId { get; set; } = null!;
        public string InitiatedByName { get; set; } = null!;
        public string? ProcessedByName { get; set; }
        public string? Notes { get; set; }
        public DateTime GetCreatedAtInVietnamTime()
        {
            return SharedPref.Utils.TimeUtils.ConvertToVietnamTime(CreatedAt);
        }
        public DateTime? GetProcessedAtInVietnamTime()
        {
            return ProcessedAt.HasValue ? SharedPref.Utils.TimeUtils.ConvertToVietnamTime(ProcessedAt.Value) : null;
        }
    }

    public class EventFundDetailDto
    {
        public Guid FundId { get; set; }
        public Guid EventId { get; set; }
        public string EventName { get; set; } = null!;
        public string BankAccount { get; set; } = null!;
        public string BankAccountName { get; set; } = null!;
        public string BankName { get; set; } = null!;
        public Guid EventManagerId { get; set; }
        public string EventManagerName { get; set; } = null!;
        public decimal TotalRevenue { get; set; }
        public decimal TotalWithdrawn { get; set; }
        public decimal AvailableBalance { get; set; }
        public decimal PlatformFeeRate { get; set; }
        public decimal PlatformFeePaid { get; set; }
        public string FundStatus { get; set; } = null!;
        public bool IsWithdrawalEnabled { get; set; }
        public DateTime? WithdrawalRequestedAt { get; set; }
        public DateTime? LastWithdrawalAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        // Helper methods
        public DateTime GetCreatedAtInVietnamTime() => SharedPref.Utils.TimeUtils.ConvertToVietnamTime(CreatedAt);
        public DateTime GetUpdatedAtInVietnamTime() => SharedPref.Utils.TimeUtils.ConvertToVietnamTime(UpdatedAt);
        public DateTime? GetWithdrawalRequestedAtInVietnamTime() => WithdrawalRequestedAt.HasValue ? SharedPref.Utils.TimeUtils.ConvertToVietnamTime(WithdrawalRequestedAt.Value) : null;
        public DateTime? GetLastWithdrawalAtInVietnamTime() => LastWithdrawalAt.HasValue ? SharedPref.Utils.TimeUtils.ConvertToVietnamTime(LastWithdrawalAt.Value) : null;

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