namespace SharedPref.Enums
{
    public enum TicketOrderStatus
    {
        Pending = 0,
        Paid = 1,
        Cancelled = 2,
        Refunded = 3,
        Expired = 4,
        Orther = 5,
        PaymentSuccessButTicketFailed = 6, // ✅ NEW: Critical status cho rollback mechanism
        Failed = 7 // ✅ NEW: General failed status
    }
}
