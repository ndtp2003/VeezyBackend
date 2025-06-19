namespace SharedPref.Enums
{
    public enum TransactionStatus
    {
        Success = 0,         // Payment completed
        Failed = 1,          // Payment failed/rejected
        Pending = 2,         // Waiting for admin review
        Processing = 3,      // Admin approved and transferring money
        Paid = 4,           // Money transferred and confirmed
        Rejected = 5,       // Admin rejected the request
        Other = 6
    }
}
