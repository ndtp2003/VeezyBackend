using AnalyticsService.Application.DTOs.Requests;
using AnalyticsService.Application.DTOs.Responses;
using AnalyticsService.Application.Common;
using SharedPref.Enums;

namespace AnalyticsService.Application.Interfaces
{
    public interface IAnalyticsService
    {
        // Admin Dashboard Methods
        Task<ApiResponse<AdminDashboardDto>> GetAdminDashboardAsync(DashboardFilterDto filter);
        Task<ApiResponse<UserStatisticsDto>> GetUserAnalyticsAsync(AnalyticsFilterDto filter);
        Task<ApiResponse<EventStatisticsDto>> GetEventAnalyticsAsync(EventAnalyticsFilterDto filter);
        Task<ApiResponse<FinancialOverviewDto>> GetFinancialAnalyticsAsync(RevenueFilterDto filter);
        Task<ApiResponse<NewsStatisticsDto>> GetNewsAnalyticsAsync(AnalyticsFilterDto filter);
        
        // Event Manager Dashboard Methods
        Task<ApiResponse<EventManagerDashboardDto>> GetEventManagerDashboardAsync(string eventManagerId, DashboardFilterDto filter);
        Task<ApiResponse<List<RevenueByEventDto>>> GetEventManagerRevenueAsync(string eventManagerId, RevenueFilterDto filter);
        Task<ApiResponse<TicketStatisticsDto>> GetEventManagerTicketStatsAsync(string eventManagerId, AnalyticsFilterDto filter);
        Task<ApiResponse<List<UpcomingEventDto>>> GetEventManagerUpcomingEventsAsync(string eventManagerId);
        
        // Event-Specific Analytics (for detailed event dashboard)
        Task<ApiResponse<RevenueByEventDto>> GetEventRevenueAnalyticsAsync(Guid eventId, AnalyticsFilterDto filter);
        Task<ApiResponse<TicketStatisticsDto>> GetEventTicketAnalyticsAsync(Guid eventId, AnalyticsFilterDto filter);
        Task<ApiResponse<List<EventManagerActivityDto>>> GetEventActivitiesAsync(Guid eventId, AnalyticsFilterDto filter);

        // Real-time Analytics
        //Task<ApiResponse<SystemOverviewDto>> GetRealTimeSystemOverviewAsync();
        Task<ApiResponse<SystemOverviewDto>> GetRealTimeSystemOverviewAsync(OverViewAnalyticsFilterDto filter);
        Task<ApiResponse<EventManagerOverviewDto>> GetRealTimeEventManagerOverviewAsync(string eventManagerId);
        
        // Comparison Analytics
        Task<ApiResponse<List<RevenueByPeriodDto>>> CompareRevenuePeriodsAsync(RevenueFilterDto currentFilter, RevenueFilterDto comparisonFilter);
        Task<ApiResponse<PerformanceComparisonDto>> CompareEventManagerPerformanceAsync(string eventManagerId, TimePeriod currentPeriod, TimePeriod comparisonPeriod);
        
        // Export and Reporting
        Task<ApiResponse<byte[]>> ExportDashboardToPdfAsync(string dashboardType, object dashboardData); // Deprecated
        Task<ApiResponse<byte[]>> ExportAnalyticsToExcelAsync(string analyticsType, object analyticsData, SharedPref.Enums.Language language = SharedPref.Enums.Language.Default);
        
        // EventManager-specific Export
        Task<ApiResponse<byte[]>> ExportEventManagerAnalyticsToExcelAsync(string eventManagerId, string analyticsType, object analyticsData, SharedPref.Enums.Language language = SharedPref.Enums.Language.Default);
        
        // Authorization
        Task<bool> IsEventManagerAuthorizedForEventAsync(string eventManagerId, Guid eventId);
        Task<string> GetUserIdAsync(string eventManagerId);
    }
} 