namespace TicketService.Application.DTOs.Responses
{
    public class PlatformStatisticsDto
    {
        public decimal TotalRevenue { get; set; }
        public decimal TotalPlatformFee { get; set; }
        public decimal TotalWithdrawn { get; set; }
        public decimal TotalPendingWithdrawal { get; set; }
        public decimal TotalAvailableBalance { get; set; }
    }
} 