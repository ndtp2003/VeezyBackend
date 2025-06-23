using SharedPref.Enums;

namespace AnalyticsService.Application.DTOs.Responses
{
    public class EventManagerDashboardDto
    {
        public EventManagerOverviewDto Overview { get; set; } = new();
        public EventManagerFinancialDto Financial { get; set; } = new();
        public TicketStatisticsDto TicketStats { get; set; } = new();
        public List<UpcomingEventDto> UpcomingEvents { get; set; } = new();
        public List<EventManagerActivityDto> RecentActivities { get; set; } = new();
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    }

    public class EventManagerOverviewDto
    {
        public Guid EventManagerId { get; set; }
        public string EventManagerName { get; set; } = string.Empty;
        public int TotalEvents { get; set; }
        public int ActiveEvents { get; set; }
        public int CompletedEvents { get; set; }
        public int TotalTicketsSold { get; set; }
        public int TotalAttendees { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AvailableBalance { get; set; }
    }

    public class EventManagerFinancialDto
    {
        public decimal TodayRevenue { get; set; }
        public decimal WeekRevenue { get; set; }
        public decimal MonthRevenue { get; set; }
        public decimal YearRevenue { get; set; }
        public List<RevenueByEventDto> RevenueByEvent { get; set; } = new();
        public List<RevenueByPeriodDto> RevenueTimeline { get; set; } = new();
    }

    public class RevenueByEventDto
    {
        public Guid EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public decimal NetRevenue { get; set; }
        public int TicketsSold { get; set; }
        public DateTime EventDate { get; set; }
        public EventStatus Status { get; set; }
    }

    public class TicketStatisticsDto
    {
        public int TotalTicketsCreated { get; set; }
        public int TotalTicketsSold { get; set; }
        public decimal OverallSoldPercentage { get; set; }
        public decimal AverageTicketPrice { get; set; }
        public List<TicketSalesTrendDto> SalesTrend { get; set; } = new();
    }

    public class TicketSalesTrendDto
    {
        public DateTime Period { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
    }

    public class UpcomingEventDto
    {
        public Guid EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public EventStatus Status { get; set; }
        public int TotalTickets { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public int DaysUntilEvent { get; set; }
    }

    public class EventManagerActivityDto
    {
        public string ActivityType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string RelatedEntityId { get; set; } = string.Empty;
        public decimal? Amount { get; set; }
    }

    public class PerformanceComparisonDto
    {
        public ComparisonMetricsDto ThisPeriod { get; set; } = new();
        public ComparisonMetricsDto PreviousPeriod { get; set; } = new();
        public ComparisonChangesDto Changes { get; set; } = new();
    }

    public class ComparisonMetricsDto
    {
        public decimal Revenue { get; set; }
        public int TicketsSold { get; set; }
        public int Attendees { get; set; }
        public int EventsCompleted { get; set; }
        public decimal AverageTicketPrice { get; set; }
        public decimal CheckInRate { get; set; }
    }

    public class ComparisonChangesDto
    {
        public decimal RevenueChange { get; set; }
        public decimal RevenueChangePercentage { get; set; }
        public int TicketsChange { get; set; }
        public decimal TicketsChangePercentage { get; set; }
        public int AttendeesChange { get; set; }
        public decimal AttendeesChangePercentage { get; set; }
        public int EventsChange { get; set; }
        public decimal EventsChangePercentage { get; set; }
    }
} 