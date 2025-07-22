using SharedPref.Enums;
using AnalyticsService.Application.DTOs.Requests;

namespace AnalyticsService.Application.DTOs.Responses
{
    public class EventManagerDashboardDto
    {
        public EventManagerOverviewDto Overview { get; set; } = new();
        public EventManagerRevenueAnalyticsDto Financial { get; set; } = new();
        public EventManagerTicketStatsAnalyticsDto TicketStats { get; set; } = new();
        public EventManagerStaticNewsAnalyticsDto NewsAnalytics { get; set; } = new();
        public EventManagerCheckInAnalyticsDto CheckInAnalytics { get; set; } = new();
        public EventManagerEventsDto Events { get; set; } = new();
        public List<UpcomingEventDto> UpcomingEvents { get; set; } = new();
        public List<EventManagerActivityDto> RecentActivities { get; set; } = new();
        public CollaboratorAnalyticsDto CollaboratorAnalytics { get; set; } = new();
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    }

    public class EventManagerOverviewDto
    {
        public Guid EventManagerId { get; set; }
        public string EventManagerName { get; set; } = string.Empty;
        public int TotalEvents { get; set; }
        public int TotalTickets { get; set; }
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
        // Mở rộng tài chính
        public decimal TotalRevenue { get; set; }
        public decimal RevenueFilter { get; set; }
        public decimal NetRevenue { get; set; }
        public decimal NetRevenueFilter { get; set; }
        public decimal PlatformFee { get; set; }
        public decimal PlatformFeeFilter { get; set; }
        public List<RevenueByPeriodDto> PlatformFeeTimeline { get; set; } = new();
        public WithdrawalStatisticsDto WithdrawalStats { get; set; } = new();
        public WithdrawalStatisticsDto WithdrawalStatsAllTime { get; set; } = new();
    }

    public class RevenueByEventDto
    {
        public Guid EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public decimal NetRevenue { get; set; }
        public decimal PlatformFee { get; set; }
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

    // Thêm các DTO analytics mới (chỉ khung, sẽ bổ sung chi tiết sau)
    public class NewsAnalyticsDto
    {
        public int TotalNews { get; set; }
        public int PendingNews { get; set; }
        public int ApprovedNews { get; set; }
        public int RejectedNews { get; set; }
        public int VisibleNews { get; set; }
        public int HiddenNews { get; set; }
        public List<NewsTrendDto> NewsTrend { get; set; } = new(); // trend theo ngày/tuần/tháng
    }
    public class NewsTrendDto
    {
        public DateTime Period { get; set; }
        public int NewNews { get; set; }
        public int ApprovedNews { get; set; }
        public int RejectedNews { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
    }

    public class CollaboratorAnalyticsDto
    {
        public int TotalCollaborators { get; set; }
        public List<CollaboratorByEventDto> CollaboratorsByEvent { get; set; } = new();
    }
    public class CollaboratorByEventDto
    {
        public string EventId { get; set; } = string.Empty;
        public string EventName { get; set; } = string.Empty;
        public int CollaboratorCount { get; set; }
    }

    // DTO cho danh sách event owner/co-manager
    public class EventManagerEventsDto
    {
        public List<EventSummaryDto> OwnerEvents { get; set; } = new();
        public List<EventSummaryDto> CoManagerEvents { get; set; } = new();
    }
    public class EventSummaryDto
    {
        public string EventId { get; set; } = string.Empty;
        public string EventName { get; set; } = string.Empty;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public string Role { get; set; } = string.Empty; // "Owner" hoặc "CoManager"
        public EventStatus Status { get; set; }
    }

    // DTO cho dashboard thu nhỏ 1 event
    public class EventStatisticsByEventIdDto
    {
        public string EventId { get; set; } = string.Empty;
        public string EventName { get; set; } = string.Empty;
        public DateTime StartAt { get; set; }
        public DateTime EndAt { get; set; }
        public EventStatus Status { get; set; }
        public EventManagerOverviewDto Overview { get; set; } = new();
        public EventManagerRevenueAnalyticsDto Financial { get; set; } = new();
        public EventManagerTicketStatsAnalyticsDto TicketStats { get; set; } = new();
        public EventManagerStaticNewsAnalyticsDto NewsAnalytics { get; set; } = new();
        public CollaboratorAnalyticsDto CollaboratorAnalytics { get; set; } = new();
        public AttendanceByRoleDto AttendanceByRole { get; set; } = new();
        //public EventManagerCheckInAnalyticsDto CheckInAnalytics { get; set; } = new(); // nếu muốn đồng bộ luôn check-in
    }
    public class AttendanceByRoleDto
    {
        public int TotalEventManagers { get; set; }
        public int TotalCollaborators { get; set; }
        public int TotalCustomers { get; set; }
    }

    public class EventManagerRevenueAnalyticsDto
    {
        public EventManagerRevenueOverviewDto OverviewAllTime { get; set; } = new();
        public EventManagerRevenueOverviewDto OverviewFilter { get; set; } = new();
        public List<RevenueByPeriodDto> RevenueTrend { get; set; } = new();
        public List<RevenueByEventDto> RevenueByEvent { get; set; } = new();
    }
    public class EventManagerRevenueOverviewDto
    {
        public decimal TotalRevenue { get; set; }
        public decimal NetRevenue { get; set; }
        public decimal PlatformFee { get; set; }
        public int TicketsSold { get; set; }
        public int TransactionCount { get; set; }
    }

    public class EventManagerTicketStatsAnalyticsDto
    {
        public EventManagerTicketStatsOverviewDto OverviewAllTime { get; set; } = new();
        public EventManagerTicketStatsOverviewDto OverviewFilter { get; set; } = new();
        public List<TicketSalesTrendDto> SalesTrend { get; set; } = new();
    }
    public class EventManagerTicketStatsOverviewDto
    {
        public int TotalTicketsCount { get; set; }
        public int TotalTicketsCreated { get; set; }
        public int TotalTicketsSold { get; set; }
        public decimal OverallSoldPercentage { get; set; }
        public decimal AverageTicketPrice { get; set; }
    }

    public class EventManagerStaticNewsAnalyticsDto
    {
        public NewsOverviewDto OverviewAllTime { get; set; } = new();
        public NewsOverviewDto OverviewFilter { get; set; } = new();
        public List<NewsTrendDto> NewsTrend { get; set; } = new();
        public GroupBy GroupBy { get; set; }
    }

    public class EventManagerCheckInAnalyticsDto
    {
        public CheckInOverviewDto OverviewAllTime { get; set; } = new();
        public CheckInOverviewDto OverviewFilter { get; set; } = new();
        public List<CheckInTrendDto> CheckInTrend { get; set; } = new();
        public GroupBy GroupBy { get; set; }
    }
    public class CheckInOverviewDto
    {
        public int TotalCheckIns { get; set; }
        public int UniqueUsersCheckedIn { get; set; }
        public int TotalAttendance { get; set; }
        public int TotalTicketsSold { get; set; }
        public decimal CheckInRate { get; set; }
        public int TotalCollaborators { get; set; }
    }
    public class CheckInTrendDto
    {
        public DateTime Period { get; set; }
        public int CheckInCount { get; set; }
        public int UniqueUserCount { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
    }
} 