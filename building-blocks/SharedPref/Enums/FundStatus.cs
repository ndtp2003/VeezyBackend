namespace SharedPref.Enums
{
    public enum FundStatus
    {
        Active = 0,        // Fund is active and receiving payments
        Frozen = 1,        // Fund is frozen (e.g., disputed event)
        Completed = 2,     // Event completed, withdrawal enabled
        Closed = 3         // Fund closed after all withdrawals
    }
} 