using AnalyticsService.Application.DTOs.Requests;
using AnalyticsService.Application.DTOs.Responses;
using SharedPref.Enums;

namespace AnalyticsService.Application.Interfaces
{
    public interface IAnalyticsRepository
    {
        // System Overview Data
        Task<SystemOverviewDto> GetSystemOverviewAsync(DateTime startDate, DateTime endDate);
        Task<List<RevenueByPeriodDto>> GetRevenueTimelineAsync(DateTime startDate, DateTime endDate, GroupBy groupBy);
        Task<List<TopEventRevenueDto>> GetTopEventsByRevenueAsync(DateTime startDate, DateTime endDate, int limit = 3);
        
        // User Analytics
        Task<UserGrowthDto> GetUserGrowthAsync(DateTime startDate, DateTime endDate, GroupBy groupBy);
        Task<UserDemographicsDto> GetUserDemographicsAsync(DateTime startDate, DateTime endDate);
        Task<UserActivityDto> GetUserActivityAsync(DateTime startDate, DateTime endDate);
        
        // Event Analytics
        Task<EventOverviewDto> GetEventOverviewAsync(DateTime startDate, DateTime endDate);
        Task<List<EventByStatusDto>> GetEventsByStatusAsync(DateTime startDate, DateTime endDate);
        Task<List<EventByCategoryDto>> GetEventsByCategoryAsync(DateTime startDate, DateTime endDate);
        Task<List<EventPerformanceDto>> GetTopPerformingEventsAsync(DateTime startDate, DateTime endDate, int limit = 3);
        Task<EventApprovalMetricsDto> GetEventApprovalMetricsAsync(DateTime startDate, DateTime endDate, GroupBy groupBy);
        
        // Platform Financial Data
        Task<FinancialOverviewDto> GetFinancialOverviewAsync(DateTime startDate, DateTime endDate, GroupBy groupBy);
        Task<WithdrawalStatisticsDto> GetWithdrawalStatisticsAsync(DateTime startDate, DateTime endDate);
        Task<PlatformFeeBreakdownDto> GetPlatformFeeBreakdownAsync(DateTime startDate, DateTime endDate);
        
        // News Analytics
        Task<(NewsOverviewDto overviewAllTime, NewsOverviewDto overviewFilter)> GetNewsOverviewAsync(DateTime? startDate, DateTime? endDate);
        Task<List<NewsByStatusDto>> GetNewsByStatusAsync(DateTime startDate, DateTime endDate);
        Task<List<NewsByEventDto>> GetNewsByEventAsync(DateTime startDate, DateTime endDate, int limit = 5);
        Task<List<NewsByAuthorDto>> GetNewsByAuthorAsync(DateTime startDate, DateTime endDate, int limit = 5);
        Task<List<RecentNewsDto>> GetRecentNewsAsync(DateTime startDate, DateTime endDate, int limit = 5);
        Task<NewsApprovalMetricsDto> GetNewsApprovalMetricsAsync(DateTime startDate, DateTime endDate, GroupBy groupBy);
        Task<List<NewsGrowthByPeriodDto>> GetNewsGrowthAsync(DateTime startDate, DateTime endDate, GroupBy groupBy);
        
        // Event Manager Specific Data
        Task<EventManagerOverviewDto> GetEventManagerOverviewAsync(string eventManagerId, DateTime startDate, DateTime endDate);
        Task<EventManagerRevenueAnalyticsDto> GetEventManagerRevenueAsync(string eventManagerId, DateTime startDate, DateTime endDate, GroupBy groupBy);
        Task<EventManagerTicketStatsAnalyticsDto> GetEventManagerTicketStatsAsync(string eventManagerId, DateTime startDate, DateTime endDate, GroupBy groupBy);
        Task<List<UpcomingEventDto>> GetEventManagerUpcomingEventsAsync(string eventManagerId);
        Task<List<EventManagerActivityDto>> GetEventManagerActivitiesAsync(string eventManagerId, DateTime startDate, DateTime endDate, int limit = 20);
        
        // Event-Specific Data
        Task<RevenueByEventDto> GetEventRevenueAsync(Guid eventId, DateTime startDate, DateTime endDate);
        Task<TicketStatisticsDto> GetEventTicketStatsAsync(Guid eventId, DateTime startDate, DateTime endDate);
        Task<List<EventManagerActivityDto>> GetEventActivitiesAsync(Guid eventId, DateTime startDate, DateTime endDate, int limit = 20);
        
        // Recent Activities
        Task<List<RecentActivityDto>> GetRecentSystemActivitiesAsync(int limit = 5);
        Task<List<EventManagerActivityDto>> GetRecentEventManagerActivitiesAsync(string eventManagerId, int limit = 5);
        
        // Helper Methods
        Task<bool> IsEventManagerAuthorizedForEventAsync(string eventManagerId, Guid eventId);
        Task<string> GetEventManagerNameAsync(string eventManagerId);
        Task<string> GetEventNameAsync(Guid eventId);
        
        // Aggregation Methods for Complex Queries
        Task<List<RevenueByPeriodDto>> GetRevenueAggregationAsync(
            DateTime startDate, 
            DateTime endDate, 
            GroupBy groupBy, 
            List<Guid>? eventIds = null, 
            List<string>? categoryIds = null,
            string? eventManagerId = null);
            
        Task<Dictionary<string, object>> GetCustomMetricsAsync(
            string metricType, 
            DateTime startDate, 
            DateTime endDate, 
            Dictionary<string, object>? parameters = null);

        Task<string> GetUserIdAsync(string eventManagerId);

        // New: EventManager analytics endpoints
        Task<EventManagerStaticNewsAnalyticsDto> GetEventManagerStaticNewsAsync(string eventManagerId, DateTime startDate, DateTime endDate, GroupBy groupBy);
        Task<EventManagerCheckInAnalyticsDto> GetEventManagerCheckInAnalyticsAsync(string eventManagerId, DateTime startDate, DateTime endDate, GroupBy groupBy);
        Task<EventManagerEventsDto> GetEventManagerEventsAsync(string eventManagerId);
        Task<EventStatisticsByEventIdDto> GetEventStatisticsByEventIdAsync(string eventManagerId, Guid eventId);
        Task<List<CollaboratorByEventDto>> GetCollaboratorsByEventIdsAsync(List<string> eventIds);
        
        // Export all data
        Task<Dictionary<string, object>> GetAllDataForExportAsync();
        Task<Dictionary<string, object>> GetEventManagerDataForExportAsync(string eventManagerId);
    }
} 