using SharedPref.Enums;
using Data.Mongo.Entities;

namespace AnalyticsService.Application.DTOs.Responses
{
    public class AdminDashboardDto
    {
        public SystemOverviewDto SystemOverview { get; set; } = new();
        public FinancialOverviewDto FinancialOverview { get; set; } = new();
        public UserStatisticsDto UserStatistics { get; set; } = new();
        public EventStatisticsDto EventStatistics { get; set; } = new();
        public NewsStatisticsDto NewsStatistics { get; set; } = new();
        public List<RecentActivityDto> RecentActivities { get; set; } = new();
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    }

    public class SystemOverviewDto
    {
        public int TotalUsers { get; set; }
        public int TotalEvents { get; set; }
        public int TotalNews { get; set; }
        public int TotalTicketsSold { get; set; }
        public int TotalTickets { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal PlatformRevenue { get; set; }
        public int PendingWithdrawals { get; set; }
        public int PendingEventApprovals { get; set; }
        public int PendingNewsApprovals { get; set; }
        public int ActiveEvents { get; set; }
        public int ActiveNews { get; set; }
        public int ActiveUsers { get; set; }
        public int CompletedEvents { get; set; }
        public int PendingReports { get; set; } // Reports that need admin attention
       

        // Growth percentages compared to previous period
        public GrowthMetricsDto Growth { get; set; } = new();
    }

    public class GrowthMetricsDto
    {
        public decimal UsersGrowth { get; set; }
        public decimal EventsGrowth { get; set; }
        public decimal RevenueGrowth { get; set; }
        public decimal TicketsGrowth { get; set; }
    }

    public class FinancialOverviewDto
    {
        public decimal? TodayRevenue { get; set; }
        public decimal? WeekRevenue { get; set; }
        public decimal? MonthRevenue { get; set; }
        public decimal? YearRevenue { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal RevenueFilter { get; set; }
        public decimal NetRevenue { get; set; }
        public decimal NetRevenueFilter { get; set; }
        public decimal PlatformFee { get; set; }
        public decimal PlatformFeeFilter { get; set; }
        public List<RevenueByPeriodDto> RevenueTimeline { get; set; } = new();
        public List<TopEventRevenueDto> TopEventsByRevenue { get; set; } = new();
        public WithdrawalStatisticsDto WithdrawalStats { get; set; } = new();
        public WithdrawalStatisticsDto WithdrawalStatsAllTime { get; set; } = new();
        public PlatformFeeBreakdownDto PlatformFees { get; set; } = new();
        public PlatformFeeBreakdownDto PlatformFeesAllTime { get; set; } = new();
    }

    public class RevenueByPeriodDto
    {
        public DateTime Period { get; set; }
        public decimal Revenue { get; set; }
        public decimal PlatformFee { get; set; }
        public int TransactionCount { get; set; }
        public string PeriodLabel { get; set; } = string.Empty; // "Jan 2024", "Week 1", etc.
    }

    public class TopEventRevenueDto
    {
        public Guid EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public string EventManagerName { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int TicketsSold { get; set; }
        public DateTime EventDate { get; set; }
        public EventStatus Status { get; set; }
    }

    public class WithdrawalStatisticsDto
    {
        public int TotalRequests { get; set; }
        public int PendingRequests { get; set; }
        public int ApprovedRequests { get; set; }
        public int RejectedRequests { get; set; }
        public decimal TotalWithdrawn { get; set; }
        public decimal PendingAmount { get; set; }
        public decimal AverageWithdrawalAmount { get; set; }
        public double AverageProcessingTimeHours { get; set; }
    }

    public class PlatformFeeBreakdownDto
    {
        public decimal TotalCollected { get; set; }
        public decimal TotalCollectFilter { get; set; }
        public decimal AveragePerEventFilter { get; set; }
        public decimal AveragePerEvent { get; set; }
        public List<PlatformFeeByEventDto> TopContributingEvents { get; set; } = new();
    }

    public class PlatformFeeByEventDto
    {
        public Guid EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public decimal FeeCollected { get; set; }
        public decimal EventRevenue { get; set; }
    }

    public class UserStatisticsDto
    {
        public UserGrowthDto Growth { get; set; } = new();
        public UserDemographicsDto Demographics { get; set; } = new();
        public UserActivityDto Activity { get; set; } = new();
    }

    public class UserGrowthDto
    {
        public int? NewUsersToday { get; set; }
        public int? NewUsersThisWeek { get; set; }
        public int? NewUsersThisMonth { get; set; }
        public int? NewUsersThisYear { get; set; }
        public int TotalUsers { get; set; }
        public int NewUsers { get; set; }
        public int ActiveNewUsers { get; set; }
        public int InactiveNewUsers { get; set; }
        public int OnlineUsers { get; set; }
        public List<UserGrowthByPeriodDto> GrowthChart { get; set; } = new();
        
        // User breakdown by role
        public Dictionary<string, int> UsersByRole { get; set; } = new();
        public int ActiveUsers { get; set; }
        public int InactiveUsers { get; set; }
    }

    public class UserGrowthByPeriodDto
    {
        public DateTime Period { get; set; }
        public int NewUsers { get; set; }
        public int NewActiveUsers { get; set; }
        public int TotalUsers { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
    }

    public class UserDemographicsDto
    {
        public Dictionary<string, int> UsersByGender { get; set; } = new();
        public Dictionary<string, int> UsersByLocation { get; set; } = new();
        public Dictionary<string, int> UsersByAgeGroup { get; set; } = new();
        public double AverageAge { get; set; }
    }

    public class UserActivityDto
    {
        public int DailyActiveUsers { get; set; }
        public int WeeklyActiveUsers { get; set; }
        public int MonthlyActiveUsers { get; set; }
        public List<UserActivityByPeriodDto> ActivityTrend { get; set; } = new();
    }

    public class UserActivityByPeriodDto
    {
        public DateTime Period { get; set; }
        public int ActiveUsers { get; set; }
        public int NewUsers { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
    }

    public class EventStatisticsDto
    {
        public EventOverviewDto Overview { get; set; } = new();
        public List<EventByStatusDto> EventsByStatus { get; set; } = new();
        public List<EventByCategoryDto> EventsByCategory { get; set; } = new();
        public List<EventPerformanceDto> TopPerformingEvents { get; set; } = new();
        public EventApprovalMetricsDto ApprovalMetrics { get; set; } = new();
    }

    public class EventOverviewDto
    {
        public int TotalEvents { get; set; }
        public int TotalActiveEvents { get; set; }
        public int TotalEventsFilter { get; set; }  
        public int TotalActiveEventsFilter { get; set; }
        public int? EventsThisMonth { get; set; }
        public int? EventsThisYear { get; set; }
        public int UpcomingEvents { get; set; }
        public int OngoingEvents { get; set; }
        public int CompletedEvents { get; set; }
        public int PendingEvents { get; set; }
        public int RejectedEvents { get; set; }
        public int CancelledEvents { get; set; }
        public decimal AverageTicketPrice { get; set; }
        public double AverageEventDuration { get; set; } // in hours
        public int CompletedEventsFilter { get; set; }
        public int PendingEventsFilter { get; set; }
        public int RejectedEventsFilter { get; set; }
        public int CancelledEventsFilter { get; set; }
        public int UpcomingEventsFilter { get; set; }
        public int OngoingEventsFilter { get; set; }
    }

    public class EventByStatusDto
    {
        public EventStatus Status { get; set; }
        public int Count { get; set; }
        public decimal Percentage { get; set; }
    }

    public class EventByCategoryDto
    {
        public string CategoryId { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Revenue { get; set; }
        public int TicketsSold { get; set; }
    }

    public class EventPerformanceDto
    {
        public Guid EventId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public string EventManagerName { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int TicketsSold { get; set; }
        public int TotalTickets { get; set; }
        public decimal SoldPercentage { get; set; }
        public DateTime EventDate { get; set; }
        public EventStatus Status { get; set; }
    }

    public class EventApprovalMetricsDto
    {
        public int TotalEvents { get; set; }
        public int PendingApprovals { get; set; }
        public int NewEvents { get; set; }
        public int? ApprovedToday { get; set; }
        public int? RejectedToday { get; set; }
        public int? ApprovedThisWeek { get; set; }
        public int? RejectedThisWeek { get; set; }
        public int ApprovedEvents { get; set; }
        public int RejectedEvents { get; set; }
        public int CancelledEvents { get; set; }
        public double AverageApprovalTimeHours { get; set; }
        public List<EventApprovalTrendDto> ApprovalTrend { get; set; } = new();
    }

    public class EventApprovalTrendDto
    {
        public DateTime Period { get; set; }
        public int NewEvents { get; set; }
        public int Approved { get; set; }
        public int Rejected { get; set; }
        public int Pending { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
    }

    public class RecentActivityDto
    {
        public string ActivityType { get; set; } = string.Empty; // "USER_REGISTERED", "EVENT_CREATED", "WITHDRAWAL_REQUESTED", etc.
        public string Description { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string RelatedEntityId { get; set; } = string.Empty; // EventId, UserId, etc.
        public string RelatedEntityType { get; set; } = string.Empty; // "Event", "User", "Withdrawal"
    }

    public class NewsStatisticsDto
    {
        public NewsOverviewDto Overview { get; set; } = new();
        public List<NewsByStatusDto> NewsByStatus { get; set; } = new();
        public List<NewsByEventDto> NewsByEvent { get; set; } = new();
        public List<NewsByAuthorDto> NewsByAuthor { get; set; } = new();
        public List<RecentNewsDto> RecentNews { get; set; } = new();
        public NewsApprovalMetricsDto ApprovalMetrics { get; set; } = new();
        public List<NewsGrowthByPeriodDto> GrowthTrend { get; set; } = new();
    }

    public class NewsOverviewDto
    {
        public int TotalNews { get; set; }
        public int TotalNewsActive { get; set; }
        public int? NewsToday { get; set; }
        public int? NewsThisWeek { get; set; }
        public int? NewsThisMonth { get; set; }
        public int? NewsThisYear { get; set; }
        public int PendingNews { get; set; }
        public int ApprovedNews { get; set; }
        public int RejectedNews { get; set; }
        public int VisibleNews { get; set; }
        public int HiddenNews { get; set; }
    }

    public class NewsByStatusDto
    {
        public NewsStatus Status { get; set; }
        public int Count { get; set; }
        public decimal Percentage { get; set; }
    }

    public class NewsByEventDto
    {
        public string EventId { get; set; } = string.Empty;
        public string EventName { get; set; } = string.Empty;
        public int NewsCount { get; set; }
        public int ApprovedCount { get; set; }
        public int? PendingCount { get; set; }
        public DateTime LastNewsDate { get; set; }
    }

    public class NewsByAuthorDto
    {
        public string AuthorId { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public int TotalNews { get; set; }
        public int ApprovedNews { get; set; }
        public int? PendingNews { get; set; }
        public int? RejectedNews { get; set; }
        public decimal ApprovalRate { get; set; }
        public DateTime LastNewsDate { get; set; }
    }

    public class RecentNewsDto
    {
        public Guid NewsId { get; set; }
        public string NewsTitle { get; set; } = string.Empty;
        public string EventName { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public NewsStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
    }

    public class NewsApprovalMetricsDto
    {
        public int TotalNews { get; set; }
        public int PendingApprovals { get; set; }
        public int ApprovedNews { get; set; }
        public int RejectedNews { get; set; }
        public int VisibleNews { get; set; }
        public int HiddenNews { get; set; }
        public int? ApprovedToday { get; set; }
        public int? RejectedToday { get; set; }
        public int? ApprovedThisWeek { get; set; }
        public int? RejectedThisWeek { get; set; }
        public double AverageApprovalTimeHours { get; set; }
        public decimal ApprovalRate { get; set; }
        public List<NewsApprovalTrendDto> ApprovalTrend { get; set; } = new();
    }

    public class NewsApprovalTrendDto
    {
        public DateTime Period { get; set; }
        public int NewNews { get; set; }
        public int Approved { get; set; }
        public int Rejected { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
    }

    public class NewsGrowthByPeriodDto
    {
        public DateTime Period { get; set; }
        public int NewNews { get; set; }
        public int TotalNews { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
    }
} 