using SharedPref.Enums;

namespace AnalyticsService.Application.DTOs.Requests
{
    public class AnalyticsFilterDto
    {
        public TimePeriod Period { get; set; } = TimePeriod.Last30Days;
        public DateTime? CustomStartDate { get; set; }
        public DateTime? CustomEndDate { get; set; }

        // For comparison
        public bool IncludeComparison { get; set; } = false;
        public TimePeriod? ComparisonPeriod { get; set; }

        // Grouping
        public GroupBy GroupBy { get; set; } = GroupBy.Day;
    }

    public enum GroupBy
    {
        Hour,
        Day,
        Week,
        Month,
        Quarter,
        Year
    }

    public enum TimePeriodDashboard
    { 
        Day, 
        Week, 
        Month, 
        Year,
        AllTime,
        Custom
    }
    public class DashboardFilterDto : AnalyticsFilterDto
    {
        public List<string> IncludeMetrics { get; set; } = new();
        public bool IncludeRealtimeData { get; set; } = true;
    }

    public class RevenueFilterDto : AnalyticsFilterDto
    {
        public List<Guid>? EventIds { get; set; }
        public List<string>? CategoryIds { get; set; }
        public PaymentStatus? PaymentStatus { get; set; }
    }

    public class EventAnalyticsFilterDto : AnalyticsFilterDto
    {
        public Guid? EventManagerId { get; set; }
        public SharedPref.Enums.EventStatus? EventStatus { get; set; }
        public List<string>? CategoryIds { get; set; }
    }

    public class OverViewAnalyticsFilterDto
    {
        public TimePeriodDashboard Period { get; set; } = TimePeriodDashboard.AllTime;
        public DateTime? CustomStartDate { get; set; }
        public DateTime? CustomEndDate { get; set; }
        //public GroupBy GroupBy { get; set; } = GroupBy.Year;
    }
}