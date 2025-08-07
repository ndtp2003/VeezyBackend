using AnalyticsService.Application.Interfaces;
using AnalyticsService.Application.DTOs.Requests;
using AnalyticsService.Application.DTOs.Responses;
using AnalyticsService.Application.Common;
using SharedPref.Enums;
using SharedPref.Utils;
using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using MongoDB.Bson;
using OfficeOpenXml;

namespace AnalyticsService.Infrastructure.Services
{
    public class AnalyticsServiceImpl : IAnalyticsService
    {
        private readonly IAnalyticsRepository _repository;
        private readonly MongoDbContext _context;

        public AnalyticsServiceImpl(IAnalyticsRepository repository, MongoDbContext context)
        {
            _repository = repository;
            _context = context;
        }

        public async Task<ApiResponse<AdminDashboardDto>> GetAdminDashboardAsync(DashboardFilterDto filter)
        {
            try
            {
                // Set default period to ThisMonth if not specified
                if (filter.Period == default)
                {
                    filter.Period = TimePeriod.ThisMonth;
                }
                
                var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                
                // Get previous period for comparison (default to LastMonth)
                var comparisonPeriod = filter.Period == TimePeriod.ThisMonth ? TimePeriod.LastMonth : 
                                      filter.Period == TimePeriod.ThisWeek ? TimePeriod.LastWeek :
                                      filter.Period == TimePeriod.ThisYear ? TimePeriod.LastYear : TimePeriod.LastMonth;
                var (prevStartDate, prevEndDate) = DateRangeUtils.GetDateRange(comparisonPeriod);

                var systemOverview = await _repository.GetSystemOverviewAsync(startDate, endDate);
                var prevSystemOverview = await _repository.GetSystemOverviewAsync(prevStartDate, prevEndDate);
                
                // Calculate growth metrics
                systemOverview.Growth = CalculateGrowthMetrics(systemOverview, prevSystemOverview);
                
                var financialOverview = await _repository.GetFinancialOverviewAsync(startDate, endDate, filter.GroupBy);
                var recentActivities = await _repository.GetRecentSystemActivitiesAsync(5);
                
                // Get user statistics
                var userGrowth = await _repository.GetUserGrowthAsync(startDate, endDate, filter.GroupBy);
                var userDemographics = await _repository.GetUserDemographicsAsync(startDate, endDate);
                //var userActivity = await _repository.GetUserActivityAsync(startDate, endDate);
                
                var userStatistics = new UserStatisticsDto
                {
                    Growth = userGrowth,
                    Demographics = userDemographics,
                    //Activity = userActivity
                };
                
                // Get event statistics
                var eventOverview = await _repository.GetEventOverviewAsync(startDate, endDate);
                var eventsByStatus = await _repository.GetEventsByStatusAsync(startDate, endDate);
                var eventsByCategory = await _repository.GetEventsByCategoryAsync(startDate, endDate);
                var topPerformingEvents = await _repository.GetTopPerformingEventsAsync(startDate, endDate, 3);
                var eventApprovalMetrics = await _repository.GetEventApprovalMetricsAsync(startDate, endDate, filter.GroupBy);
                
                var eventStatistics = new EventStatisticsDto
                {
                    Overview = eventOverview,
                    EventsByStatus = eventsByStatus,
                    EventsByCategory = eventsByCategory,
                    TopPerformingEvents = topPerformingEvents,
                    ApprovalMetrics = eventApprovalMetrics
                };

                // Get news statistics
                var (overviewAllTime, overviewFilter) = await _repository.GetNewsOverviewAsync(startDate, endDate);
                //var newsByStatus = await _repository.GetNewsByStatusAsync(startDate, endDate);
                var newsByEvent = await _repository.GetNewsByEventAsync(startDate, endDate, 3);
                var newsByAuthor = await _repository.GetNewsByAuthorAsync(startDate, endDate, 3);
                //var recentNews = await _repository.GetRecentNewsAsync(startDate, endDate, 5);
                var newsApprovalMetrics = await _repository.GetNewsApprovalMetricsAsync(startDate, endDate, filter.GroupBy);
                //var newsGrowthTrend = await _repository.GetNewsGrowthAsync(startDate, endDate, filter.GroupBy);
                
                var newsStatistics = new NewsStatisticsDto
                {
                    Overview = overviewFilter,
                    //NewsByStatus = newsByStatus,
                    NewsByEvent = newsByEvent,
                    NewsByAuthor = newsByAuthor,
                    //RecentNews = recentNews,
                    ApprovalMetrics = newsApprovalMetrics,
                    //GrowthTrend = newsGrowthTrend
                };

                var dashboard = new AdminDashboardDto
                {
                    SystemOverview = systemOverview,
                    FinancialOverview = financialOverview,
                    UserStatistics = userStatistics,
                    EventStatistics = eventStatistics,
                    NewsStatistics = newsStatistics,
                    RecentActivities = recentActivities,
                    GeneratedAt = DateTime.UtcNow
                };

                return ApiResponse<AdminDashboardDto>.Success(dashboard);
            }
            catch (Exception ex)
            {
                return ApiResponse<AdminDashboardDto>.Fail(500, "An error occurred while retrieving admin dashboard data.");
            }
        }

        public async Task<ApiResponse<EventManagerDashboardDto>> GetEventManagerDashboardAsync(string eventManagerId, DashboardFilterDto filter)
        {
            try
            {
                // Set default period to ThisMonth if not specified
                if (filter.Period == default)
                {
                    filter.Period = TimePeriod.ThisMonth;
                }
                
                var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);

                var overview = await _repository.GetEventManagerOverviewAsync(eventManagerId, startDate, endDate);
                //var upcomingEvents = await _repository.GetEventManagerUpcomingEventsAsync(eventManagerId);
                var recentActivities = await _repository.GetRecentEventManagerActivitiesAsync(eventManagerId, 5);

                // Dùng các method analytics mới
                var revenueTask = GetEventManagerRevenueAsync(eventManagerId, new RevenueFilterDto {
                    Period = filter.Period,
                    CustomStartDate = filter.CustomStartDate,
                    CustomEndDate = filter.CustomEndDate,
                    GroupBy = filter.GroupBy
                });
                var ticketStatsTask = GetEventManagerTicketStatsAsync(eventManagerId, new AnalyticsFilterDto {
                    Period = filter.Period,
                    CustomStartDate = filter.CustomStartDate,
                    CustomEndDate = filter.CustomEndDate,
                    GroupBy = filter.GroupBy
                });
                var newsTask = GetEventManagerStaticNewsAsync(eventManagerId, new AnalyticsFilterDto {
                    Period = filter.Period,
                    CustomStartDate = filter.CustomStartDate,
                    CustomEndDate = filter.CustomEndDate,
                    GroupBy = filter.GroupBy
                });
                var checkInTask = GetEventManagerCheckInAnalyticsAsync(eventManagerId, new AnalyticsFilterDto {
                    Period = filter.Period,
                    CustomStartDate = filter.CustomStartDate,
                    CustomEndDate = filter.CustomEndDate,
                    GroupBy = filter.GroupBy
                });

                await Task.WhenAll(revenueTask, ticketStatsTask, newsTask, checkInTask);

                var eventsResult = await GetEventManagerEventsAsync(eventManagerId);
                // Lấy collaborator analytics (map đủ event)
                var events = eventsResult.Data?.OwnerEvents ?? new List<EventSummaryDto>();
                var collaborators = await _repository.GetCollaboratorsByEventIdsAsync(events.Select(e => e.EventId).ToList());
                var collaboratorAnalytics = new CollaboratorAnalyticsDto
                {
                    TotalCollaborators = collaborators.Sum(c => c.CollaboratorCount),
                    CollaboratorsByEvent = events.Select(e => new CollaboratorByEventDto {
                        EventId = e.EventId,
                        EventName = e.EventName,
                        CollaboratorCount = collaborators.FirstOrDefault(c => c.EventId == e.EventId)?.CollaboratorCount ?? 0
                    }).ToList()
                };

                var dashboard = new EventManagerDashboardDto
                {
                    Overview = overview,
                    Financial = (await revenueTask).Data ?? new EventManagerRevenueAnalyticsDto(),
                    TicketStats = (await ticketStatsTask).Data ?? new EventManagerTicketStatsAnalyticsDto(),
                    NewsAnalytics = (await newsTask).Data ?? new EventManagerStaticNewsAnalyticsDto(),
                    CheckInAnalytics = (await checkInTask).Data ?? new EventManagerCheckInAnalyticsDto(),
                    Events = eventsResult.Data,
                    CollaboratorAnalytics = collaboratorAnalytics,
                    //UpcomingEvents = upcomingEvents,
                    RecentActivities = recentActivities,
                    GeneratedAt = DateTime.UtcNow
                };

                return ApiResponse<EventManagerDashboardDto>.Success(dashboard);
            }
            catch (Exception ex)
            {
                return ApiResponse<EventManagerDashboardDto>.Fail(500, "An error occurred while retrieving event manager dashboard data.");
            }
        }

        private async Task<decimal> CalculateRevenueForEventManager(List<string> eventIds, DateTime startDate, DateTime endDate)
        {
            if (!eventIds.Any()) return 0;
            
            var orders = await _context.TicketOrders
                .Find(Builders<TicketOrder>.Filter.In(o => o.EventId, eventIds))
                .ToListAsync();
                
            var orderIds = orders.Select(o => o.OrderId).ToList();
            
            var payments = await _context.Payments
                .Find(Builders<Payment>.Filter.And(
                    Builders<Payment>.Filter.In(p => p.OrderId, orderIds),
                    Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success),
                    Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                    Builders<Payment>.Filter.Lt(p => p.PaidAt, endDate)
                ))
                .ToListAsync();
                
            return payments.Sum(p => p.Amount);
        }

        // Individual analytics implementations
        public async Task<ApiResponse<UserStatisticsDto>> GetUserAnalyticsAsync(AnalyticsFilterDto filter)
        {
            try
            {
                if (filter == null)
                {
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Today)
                {
                    filter.GroupBy = GroupBy.Hour;
                }
                else if (filter.Period == TimePeriod.ThisWeek)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy != GroupBy.Day )
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last7Days)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Week)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Month)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Year)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy == GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Month;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy != GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else
                {
                    // If no valid period or group by is set, default to Last30Days and GroupBy.Day
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }

                var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                
                // Get user statistics
                var userGrowth = await _repository.GetUserGrowthAsync(startDate, endDate, filter.GroupBy);
                var userDemographics = await _repository.GetUserDemographicsAsync(startDate, endDate);
                //var userActivity = await _repository.GetUserActivityAsync(startDate, endDate);
                
                var userStatistics = new UserStatisticsDto
                {
                    Growth = userGrowth,
                    Demographics = userDemographics,
                    //Activity = userActivity
                };
                
                return ApiResponse<UserStatisticsDto>.Success(userStatistics);
            }
            catch (Exception ex)
            {
                return ApiResponse<UserStatisticsDto>.Fail(500, "An error occurred while retrieving user analytics data.");
            }
        }

        public async Task<ApiResponse<EventStatisticsDto>> GetEventAnalyticsAsync(EventAnalyticsFilterDto filter)
        {
            try
            {
                if (filter == null)
                {
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Today)
                {
                    filter.GroupBy = GroupBy.Hour;
                }
                else if (filter.Period == TimePeriod.ThisWeek)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last7Days)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Week)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Month)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Year)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy == GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Month;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy != GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else
                {
                    // If no valid period or group by is set, default to Last30Days and GroupBy.Day
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }

                var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                
                // Get event statistics
                var eventOverview = await _repository.GetEventOverviewAsync(startDate, endDate);
                //var eventsByStatus = await _repository.GetEventsByStatusAsync(startDate, endDate);
                var eventsByCategory = await _repository.GetEventsByCategoryAsync(startDate, endDate);
                var topPerformingEvents = await _repository.GetTopPerformingEventsAsync(startDate, endDate, 3);
                var eventApprovalMetrics = await _repository.GetEventApprovalMetricsAsync(startDate, endDate, filter.GroupBy);
                
                var eventStatistics = new EventStatisticsDto
                {
                    Overview = eventOverview,
                    //EventsByStatus = eventsByStatus,
                    EventsByCategory = eventsByCategory,
                    TopPerformingEvents = topPerformingEvents,
                    ApprovalMetrics = eventApprovalMetrics
                };
                
                return ApiResponse<EventStatisticsDto>.Success(eventStatistics);
            }
            catch (Exception ex)
            {
                return ApiResponse<EventStatisticsDto>.Fail(500, "An error occurred while retrieving event analytics data.");
            }
        }

        public async Task<ApiResponse<FinancialOverviewDto>> GetFinancialAnalyticsAsync(RevenueFilterDto filter)
        {
            try
            {
                if (filter == null)
                {
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Today)
                {
                    filter.GroupBy = GroupBy.Hour;
                }
                else if (filter.Period == TimePeriod.ThisWeek)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last7Days)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Week)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Month)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Year)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy == GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Month;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy != GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else
                {
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }

                var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);

                var financialOverview = await _repository.GetFinancialOverviewAsync(startDate, endDate, filter.GroupBy);
                
                return ApiResponse<FinancialOverviewDto>.Success(financialOverview);
            }
            catch (Exception ex)
            {
                return ApiResponse<FinancialOverviewDto>.Fail(500, "An error occurred while retrieving financial analytics data.");
            }
        }

        public async Task<ApiResponse<NewsStatisticsDto>> GetNewsAnalyticsAsync(AnalyticsFilterDto filter)
        {
            try
            {
                if (filter == null)
                {
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Today)
                {
                    filter.GroupBy = GroupBy.Hour;
                }
                else if (filter.Period == TimePeriod.ThisWeek)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last7Days)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Week)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Month)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Year)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy == GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Month;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy != GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else
                {
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }

                var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                var (overviewAllTime, overviewFilter) = await _repository.GetNewsOverviewAsync(startDate, endDate);
                //var newsByStatus = await _repository.GetNewsByStatusAsync(startDate, endDate);
                var newsByEvent = await _repository.GetNewsByEventAsync(startDate, endDate, 3);
                var newsByAuthor = await _repository.GetNewsByAuthorAsync(startDate, endDate, 3);
                //var newsGrowthTrend = await _repository.GetNewsGrowthAsync(startDate, endDate, filter.GroupBy);
                var newsApprovalMetrics = await _repository.GetNewsApprovalMetricsAsync(startDate, endDate, filter.GroupBy);
                
                var newsStatistics = new NewsStatisticsDto
                {
                    Overview = overviewFilter,
                    //NewsByStatus = newsByStatus,
                    NewsByEvent = newsByEvent,
                    NewsByAuthor = newsByAuthor,
                    //GrowthTrend = newsGrowthTrend,
                    ApprovalMetrics = newsApprovalMetrics
                };
                return ApiResponse<NewsStatisticsDto>.Success(newsStatistics);
            }
            catch (Exception ex)
            {
                return ApiResponse<NewsStatisticsDto>.Fail(500, "An error occurred while retrieving news analytics data.");
            }
        }

        public async Task<ApiResponse<EventManagerRevenueAnalyticsDto>> GetEventManagerRevenueAsync(string eventManagerId, RevenueFilterDto filter)
        {
            if (filter == null)
            {
                filter.Period = TimePeriod.Last30Days;
                filter.GroupBy = GroupBy.Day;
            }
            else if (filter.Period == TimePeriod.Today)
            {
                filter.GroupBy = GroupBy.Hour;
            }
            else if (filter.Period == TimePeriod.ThisWeek)
            {
                filter.GroupBy = GroupBy.Day;
            }
            else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy == GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Day;
            }
            else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy != GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Week;
            }
            else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy == GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Month;
            }
            else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy != GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Week;
            }
            else if (filter.Period == TimePeriod.Last7Days)
            {
                filter.GroupBy = GroupBy.Day;
            }
            else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy == GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Day;
            }
            else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy != GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Week;
            }
            else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy == GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Month;
            }
            else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy != GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Week;
            }
            else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Year;
            }
            else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Week)
            {
                filter.GroupBy = GroupBy.Week;
            }
            else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Month)
            {
                filter.GroupBy = GroupBy.Month;
            }
            else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Year)
            {
                filter.GroupBy = GroupBy.Year;
            }
            else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
            {
                filter.GroupBy = GroupBy.Year;
            }
            else if (filter.Period == TimePeriod.Custom && filter.GroupBy == GroupBy.Day)
            {
                var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                if (startDateTemp == endDateTemp)
                {
                    filter.GroupBy = GroupBy.Hour;
                }
                else if (startDateTemp.AddDays(7) >= endDateTemp)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (startDateTemp.AddMonths(1) >= endDateTemp)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (startDateTemp.AddYears(1) >= endDateTemp)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else
                {
                    filter.GroupBy = GroupBy.Year;
                }
            }
            else if (filter.Period == TimePeriod.Custom && filter.GroupBy != GroupBy.Day)
            {
                var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                if (startDateTemp == endDateTemp)
                {
                    filter.GroupBy = GroupBy.Hour;
                }
                else if (startDateTemp.AddDays(7) >= endDateTemp)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (startDateTemp.AddMonths(1) >= endDateTemp)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (startDateTemp.AddYears(1) >= endDateTemp)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else
                {
                    filter.GroupBy = GroupBy.Year;
                }
            }
            else
            {
                // If no valid period or group by is set, default to Last30Days and GroupBy.Day
                filter.Period = TimePeriod.Last30Days;
                filter.GroupBy = GroupBy.Day;
            }

            var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
            var revenue = await _repository.GetEventManagerRevenueAsync(eventManagerId, startDate, endDate, filter.GroupBy);
            return ApiResponse<EventManagerRevenueAnalyticsDto>.Success(revenue);
        }

        public async Task<ApiResponse<EventManagerTicketStatsAnalyticsDto>> GetEventManagerTicketStatsAsync(string eventManagerId, AnalyticsFilterDto filter)
        {
            try
            {
                if (filter == null)
                {
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Today)
                {
                    filter.GroupBy = GroupBy.Hour;
                }
                else if (filter.Period == TimePeriod.ThisWeek)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last7Days)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Week)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Month)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Year)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy == GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Month;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy != GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else
                {
                    // If no valid period or group by is set, default to Last30Days and GroupBy.Day
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                
                var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                var ticketStats = await _repository.GetEventManagerTicketStatsAsync(eventManagerId, startDate, endDate, filter.GroupBy);
                return ApiResponse<EventManagerTicketStatsAnalyticsDto>.Success(ticketStats);
            }
            catch (Exception ex)
            {
                return ApiResponse<EventManagerTicketStatsAnalyticsDto>.Fail(500, "An error occurred while retrieving ticket statistics data.");
            }
        }

        public async Task<ApiResponse<List<UpcomingEventDto>>> GetEventManagerUpcomingEventsAsync(string eventManagerId)
        {
            var upcomingEvents = await _repository.GetEventManagerUpcomingEventsAsync(eventManagerId);
            return ApiResponse<List<UpcomingEventDto>>.Success(upcomingEvents);
        }

        public async Task<ApiResponse<RevenueByEventDto>> GetEventRevenueAnalyticsAsync(Guid eventId, AnalyticsFilterDto filter)
        {
            return ApiResponse<RevenueByEventDto>.Success(new RevenueByEventDto());
        }

        public async Task<ApiResponse<TicketStatisticsDto>> GetEventTicketAnalyticsAsync(Guid eventId, AnalyticsFilterDto filter)
        {
            return ApiResponse<TicketStatisticsDto>.Success(new TicketStatisticsDto());
        }

        public async Task<ApiResponse<List<EventManagerActivityDto>>> GetEventActivitiesAsync(Guid eventId, AnalyticsFilterDto filter)
        {
            return ApiResponse<List<EventManagerActivityDto>>.Success(new List<EventManagerActivityDto>());
        }

        public async Task<ApiResponse<SystemOverviewDto>> GetRealTimeSystemOverviewAsync(OverViewAnalyticsFilterDto filter)
        {
            try
            {
                if (filter == null)
                {
                    filter = new OverViewAnalyticsFilterDto
                    {
                        Period = TimePeriodDashboard.AllTime,
                        CustomStartDate = null,
                        CustomEndDate = null
                    };
                }

                else if (filter.Period == TimePeriodDashboard.AllTime)
                {
                    filter.CustomStartDate = new DateTime(2020, 1, 1);
                    filter.CustomEndDate = DateTime.UtcNow;
                }
                else if (filter.Period == TimePeriodDashboard.Year) {
                    filter.CustomStartDate = new DateTime(DateTime.UtcNow.Year, 1, 1);
                    filter.CustomEndDate = DateTime.UtcNow;
                }
                else if (filter.Period == TimePeriodDashboard.Month)
                {
                    filter.CustomStartDate = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
                    filter.CustomEndDate = DateTime.UtcNow;
                }
                else if (filter.Period == TimePeriodDashboard.Week)
                {
                    var startOfWeek = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek);
                    filter.CustomStartDate = startOfWeek;
                    filter.CustomEndDate = DateTime.UtcNow;
                }
                else if (filter.Period == TimePeriodDashboard.Day)
                {
                    filter.CustomStartDate = DateTime.UtcNow.Date;
                    filter.CustomEndDate = DateTime.UtcNow;
                }
                else if (filter.Period == TimePeriodDashboard.Custom)
                {
                    if (filter.CustomStartDate == null || filter.CustomEndDate == null)
                    {
                        return ApiResponse<SystemOverviewDto>.Fail(400, "Custom date range must be specified for custom period.");
                    }
                    else if (filter.CustomStartDate > filter.CustomEndDate)
                    {
                        return ApiResponse<SystemOverviewDto>.Fail(400, "Custom start date cannot be after end date.");
                    }
                    else if (filter.CustomStartDate < new DateTime(2020, 1, 1))
                    {
                        return ApiResponse<SystemOverviewDto>.Fail(400, "Custom start date cannot be before system inception (2020-01-01).");
                    }
                    else if (filter.CustomEndDate > DateTime.UtcNow)
                    {
                        filter.CustomEndDate = DateTime.UtcNow;
                    }
                    else if (filter.CustomStartDate == filter.CustomEndDate)
                    {
                        filter.CustomEndDate = filter.CustomStartDate.Value.AddDays(1);
                    }
                    else {
                        filter.CustomEndDate = filter.CustomEndDate.Value.AddSeconds(-1);
                    }
                }
                else
                {
                    return ApiResponse<SystemOverviewDto>.Fail(400, "Invalid period specified for real-time overview.");
                }
                var startDate = filter.CustomStartDate ?? new DateTime(2020, 1, 1); // Default to system inception
                var endDate = filter.CustomEndDate ?? DateTime.UtcNow; // Default to current time
                if (startDate > endDate)
                {
                    return ApiResponse<SystemOverviewDto>.Fail(400, "Start date cannot be after end date.");
                }
                var overview = await _repository.GetSystemOverviewAsync(startDate, endDate);
                
                return ApiResponse<SystemOverviewDto>.Success(overview);
            }
            catch (Exception ex)
            {
                return ApiResponse<SystemOverviewDto>.Fail(500, "An error occurred while retrieving real-time system overview.");
            }
        }

        public async Task<ApiResponse<EventManagerOverviewDto>> GetRealTimeEventManagerOverviewAsync(string eventManagerId)
        {
            var now = DateTime.UtcNow;
            var startOfDay = now.Date;
            var overview = await _repository.GetEventManagerOverviewAsync(eventManagerId, startOfDay, now);
            return ApiResponse<EventManagerOverviewDto>.Success(overview);
        }

        public async Task<ApiResponse<List<RevenueByPeriodDto>>> CompareRevenuePeriodsAsync(RevenueFilterDto currentFilter, RevenueFilterDto comparisonFilter)
        {
            return ApiResponse<List<RevenueByPeriodDto>>.Success(new List<RevenueByPeriodDto>());
        }

        public async Task<ApiResponse<PerformanceComparisonDto>> CompareEventManagerPerformanceAsync(string eventManagerId, TimePeriod currentPeriod, TimePeriod comparisonPeriod)
        {
            return ApiResponse<PerformanceComparisonDto>.Success(new PerformanceComparisonDto());
        }

        public async Task<ApiResponse<byte[]>> ExportDashboardToPdfAsync(string dashboardType, object dashboardData)
        {
            // PDF export removed - not needed
            return ApiResponse<byte[]>.Fail(501, "PDF export has been deprecated. Please use Excel export instead.");
        }

        public async Task<ApiResponse<byte[]>> ExportAnalyticsToExcelAsync(string analyticsType, object analyticsData, Language language = Language.Default)
        {
            try
            {
                // Create a simple CSV content that Excel can open
                var csvContent = GenerateExcelCsvContent(analyticsType, analyticsData, language);
                
                // Convert to bytes with UTF-8 BOM for proper Excel compatibility
                var preamble = System.Text.Encoding.UTF8.GetPreamble();
                var contentBytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
                var result = new byte[preamble.Length + contentBytes.Length];
                preamble.CopyTo(result, 0);
                contentBytes.CopyTo(result, preamble.Length);
                
                return ApiResponse<byte[]>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<byte[]>.Fail(500, $"Error generating Excel: {ex.Message}");
            }
        }

        public async Task<ApiResponse<byte[]>> ExportEventManagerAnalyticsToExcelAsync(string eventManagerId, string analyticsType, object analyticsData, Language language = Language.Default)
        {
            try
            {
                // Create EventManager-specific CSV content
                var csvContent = await GenerateEventManagerCsvContent(eventManagerId, analyticsType, analyticsData, language);
                
                // Convert to bytes with UTF-8 BOM for proper Excel compatibility
                var preamble = System.Text.Encoding.UTF8.GetPreamble();
                var contentBytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
                var result = new byte[preamble.Length + contentBytes.Length];
                preamble.CopyTo(result, 0);
                contentBytes.CopyTo(result, preamble.Length);
                
                return ApiResponse<byte[]>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<byte[]>.Fail(500, $"Error generating EventManager Excel: {ex.Message}");
            }
        }
        
        private string GenerateExcelCsvContent(string analyticsType, object analyticsData, Language language)
        {
            var csv = new System.Text.StringBuilder();
            
            // Header with localized text
            csv.AppendLine(LocalizationService.GetText("export_title", language));
            csv.AppendLine($"{LocalizationService.GetText("report_type", language)},{LocalizationService.GetText(analyticsType.ToLower(), language)}");
            csv.AppendLine($"{LocalizationService.GetText("generated_at", language)},{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            csv.AppendLine($"{LocalizationService.GetText("data_export", language)},{DateTime.Now:yyyyMMdd}");
            csv.AppendLine(); // Empty line
            
            // Parse real data and create meaningful CSV content
            if (analyticsData != null)
            {
                try
                {
                    switch (analyticsType.ToLower())
                    {
                        case "revenue":
                            GenerateRevenueCSV(csv, analyticsData, language);
                            break;
                            
                        case "tickets":
                            GenerateTicketCSV(csv, analyticsData, language);
                            break;
                            
                        case "dashboard":
                            GenerateDashboardCSV(csv, analyticsData, language);
                            break;
                            
                        case "users":
                            GenerateUserAnalyticsCSV(csv, analyticsData, language);
                            break;
                            
                        case "events": 
                            GenerateEventAnalyticsCSV(csv, analyticsData, language);
                            break;
                            
                        case "financial":
                            GenerateFinancialAnalyticsCSV(csv, analyticsData, language);
                            break;
                            
                        case "news":
                            GenerateNewsAnalyticsCSV(csv, analyticsData, language);
                            break;
                            
                        default:
                            GenerateGenericDataCSV(csv, analyticsData, language);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    csv.AppendLine(LocalizationService.GetText("data_export_section", language));
                    csv.AppendLine($"{LocalizationService.GetText("status", language)},{LocalizationService.GetText("error_processing_data", language)}");
                    csv.AppendLine($"{LocalizationService.GetText("error", language)},\"{ex.Message}\"");
                    csv.AppendLine();
                    
                    // Fallback to generic JSON data
                    GenerateGenericDataCSV(csv, analyticsData, language);
                }
            }
            else
            {
                csv.AppendLine(LocalizationService.GetText("data_export_section", language));
                csv.AppendLine($"{LocalizationService.GetText("status", language)},{LocalizationService.GetText("no_data_provided", language)}");
            }
            
            return csv.ToString();
        }
        
        private async Task<string> GenerateEventManagerCsvContent(string eventManagerId, string analyticsType, object analyticsData, Language language)
        {
            var csv = new System.Text.StringBuilder();
            
            // Get EventManager context information
            var eventManagerName = await _repository.GetEventManagerNameAsync(eventManagerId);
            var events = await _context.Events
                .Find(e => e.CreatedBy == eventManagerId)
                .ToListAsync();
            
            // EventManager-specific header with context
            csv.AppendLine($"=== {LocalizationService.GetText("event_manager_analytics_report", language)} ===");
            csv.AppendLine();
            csv.AppendLine($"{LocalizationService.GetText("event_manager", language)},{eventManagerName}");
            csv.AppendLine($"{LocalizationService.GetText("event_manager_id", language)},{eventManagerId}");
            csv.AppendLine($"{LocalizationService.GetText("total_events_managed", language)},{events.Count}");
            csv.AppendLine($"{LocalizationService.GetText("report_type", language)},{LocalizationService.GetText(analyticsType.ToLower(), language)}");
            csv.AppendLine($"{LocalizationService.GetText("generated_at", language)},{DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            csv.AppendLine($"{LocalizationService.GetText("export_date", language)},{DateTime.Now:yyyyMMdd}");
            csv.AppendLine();
            
            // Events Summary Section
            if (events.Any())
            {
                csv.AppendLine($"=== {LocalizationService.GetText("events_summary", language)} ===");
                csv.AppendLine($"{LocalizationService.GetText("event_name", language)},{LocalizationService.GetText("event_date", language)},{LocalizationService.GetText("status", language)},{LocalizationService.GetText("event_type", language)}");
                
                foreach (var evt in events.OrderByDescending(e => e.CreatedAt).Take(10))
                {
                    var status = GetEventStatusText(evt, language);
                    var categoryText = evt.CategoryIds?.Any() == true ? string.Join(", ", evt.CategoryIds) : "N/A";
                    csv.AppendLine($"\"{evt.EventName}\",{evt.StartAt:yyyy-MM-dd},{status},{categoryText}");
                }
                csv.AppendLine();
            }
            
            // Analytics Data Section
            csv.AppendLine($"=== {LocalizationService.GetText("analytics_data", language)} ===");
            
            // Parse and generate EventManager-specific analytics data
            if (analyticsData != null)
            {
                try
                {
                    switch (analyticsType.ToLower())
                    {
                        case "revenue":
                            GenerateEventManagerRevenueCSV(csv, analyticsData, language, eventManagerName);
                            break;
                            
                        case "tickets":
                            GenerateEventManagerTicketCSV(csv, analyticsData, language, eventManagerName);
                            break;
                            
                        case "dashboard":
                            GenerateEventManagerSpecificDashboardCSV(csv, analyticsData, language);
                            break;
                            
                        default:
                            GenerateEventManagerGenericCSV(csv, analyticsData, language, eventManagerName);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    csv.AppendLine($"{LocalizationService.GetText("status", language)},{LocalizationService.GetText("error_processing_data", language)}");
                    csv.AppendLine($"{LocalizationService.GetText("error", language)},\"{ex.Message}\"");
                    csv.AppendLine();
                    
                    // Fallback to generic JSON data
                    GenerateEventManagerGenericCSV(csv, analyticsData, language, eventManagerName);
                }
            }
            else
            {
                csv.AppendLine($"{LocalizationService.GetText("status", language)},{LocalizationService.GetText("no_data_provided", language)}");
            }
            
            return csv.ToString();
        }
        
        private string GetEventStatusText(Event eventEntity, Language language)
        {
            if (eventEntity.IsCancelled)
                return LocalizationService.GetText("cancelled", language);
                
            if (eventEntity.IsApproved == EventTime.Rejected)
                return LocalizationService.GetText("rejected", language);
                
            if (eventEntity.IsApproved == EventTime.Pending)
                return LocalizationService.GetText("pending_approval", language);
                
            if (eventEntity.IsApproved == EventTime.Approved)
            {
                var now = DateTime.UtcNow;
                if (eventEntity.EndAt < now)
                    return LocalizationService.GetText("completed", language);
                else if (eventEntity.StartAt <= now && eventEntity.EndAt > now)
                    return LocalizationService.GetText("active", language);
                else
                    return LocalizationService.GetText("approved", language);
            }
            
            return LocalizationService.GetText("draft", language);
        }
        
        private void GenerateRevenueCSV(System.Text.StringBuilder csv, object data, Language language)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            
            // Try different revenue data types
            try
            {
                var eventManagerFinancial = System.Text.Json.JsonSerializer.Deserialize<EventManagerFinancialDto>(jsonData);
                if (eventManagerFinancial != null)
                {
                    csv.AppendLine(LocalizationService.GetText("revenue_analytics", language));
                    csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("value", language)},{LocalizationService.GetText("currency", language)}");
                    
                    csv.AppendLine($"{LocalizationService.GetText("today_revenue", language)},{eventManagerFinancial.TodayRevenue:F2},USD");
                    csv.AppendLine($"{LocalizationService.GetText("week_revenue", language)},{eventManagerFinancial.WeekRevenue:F2},USD");
                    csv.AppendLine($"{LocalizationService.GetText("month_revenue", language)},{eventManagerFinancial.MonthRevenue:F2},USD");
                    csv.AppendLine($"{LocalizationService.GetText("year_revenue", language)},{eventManagerFinancial.YearRevenue:F2},USD");
                    
                    if (eventManagerFinancial.RevenueTimeline?.Any() == true)
                    {
                        csv.AppendLine();
                        csv.AppendLine(LocalizationService.GetText("revenue_timeline", language));
                        csv.AppendLine($"{LocalizationService.GetText("period", language)},{LocalizationService.GetText("revenue", language)}");
                        
                        foreach (var timeline in eventManagerFinancial.RevenueTimeline)
                        {
                            csv.AppendLine($"{timeline.PeriodLabel},{timeline.Revenue:F2}");
                        }
                    }
                    
                    if (eventManagerFinancial.RevenueByEvent?.Any() == true)
                    {
                        csv.AppendLine();
                        csv.AppendLine(LocalizationService.GetText("top_events", language));
                        csv.AppendLine($"{LocalizationService.GetText("event_name", language)},{LocalizationService.GetText("revenue", language)},{LocalizationService.GetText("tickets_sold", language)}");
                        
                        foreach (var evt in eventManagerFinancial.RevenueByEvent.Take(3))
                        {
                            csv.AppendLine($"\"{evt.EventName}\",{evt.Revenue:F2},{evt.TicketsSold}");
                        }
                    }
                    return;
                }
            }
            catch { }
            
            // Try List<RevenueByEventDto>
            try
            {
                var revenueByEvents = System.Text.Json.JsonSerializer.Deserialize<List<RevenueByEventDto>>(jsonData);
                if (revenueByEvents?.Any() == true)
                {
                    csv.AppendLine(LocalizationService.GetText("revenue_analytics", language));
                    csv.AppendLine($"{LocalizationService.GetText("event_name", language)},{LocalizationService.GetText("revenue", language)},{LocalizationService.GetText("net_revenue", language)},{LocalizationService.GetText("tickets_sold", language)}");
                    
                    var totalRevenue = revenueByEvents.Sum(e => e.Revenue);
                    var totalTickets = revenueByEvents.Sum(e => e.TicketsSold);
                    
                    csv.AppendLine($"{LocalizationService.GetText("total_revenue", language)},{totalRevenue:F2},USD");
                    csv.AppendLine();
                    
                    foreach (var evt in revenueByEvents.Take(3))
                    {
                        csv.AppendLine($"\"{evt.EventName}\",{evt.Revenue:F2},{evt.NetRevenue:F2},{evt.TicketsSold}");
                    }
                    return;
                }
            }
            catch { }
        }
        
        private void GenerateTicketCSV(System.Text.StringBuilder csv, object data, Language language)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            var ticketData = System.Text.Json.JsonSerializer.Deserialize<TicketStatisticsDto>(jsonData);
            
            if (ticketData != null)
            {
                csv.AppendLine(LocalizationService.GetText("ticket_analytics", language));
                csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("count", language)},{LocalizationService.GetText("percentage", language)}");
                
                csv.AppendLine($"{LocalizationService.GetText("total_tickets", language)},{ticketData.TotalTicketsCreated},100%");
                csv.AppendLine($"{LocalizationService.GetText("sold_tickets", language)},{ticketData.TotalTicketsSold},{ticketData.OverallSoldPercentage:F1}%");
                csv.AppendLine($"{LocalizationService.GetText("available_tickets", language)},{ticketData.TotalTicketsCreated - ticketData.TotalTicketsSold},{(100 - ticketData.OverallSoldPercentage):F1}%");
                csv.AppendLine($"{LocalizationService.GetText("conversion_rate", language)},{ticketData.OverallSoldPercentage:F1},%");
                csv.AppendLine($"{LocalizationService.GetText("average_ticket_price", language)},{ticketData.AverageTicketPrice:F2},USD");
                
                if (ticketData.SalesTrend?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("sales_trend", language));
                    csv.AppendLine($"{LocalizationService.GetText("period", language)},{LocalizationService.GetText("tickets_sold", language)},{LocalizationService.GetText("revenue", language)}");
                    
                    foreach (var trend in ticketData.SalesTrend.Take(5))
                    {
                        csv.AppendLine($"{trend.PeriodLabel},{trend.TicketsSold},{trend.Revenue:F2}");
                    }
                }
            }
        }
        
        private void GenerateDashboardCSV(System.Text.StringBuilder csv, object data, Language language)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            
            // Try different dashboard types
            try
            {
                var adminDashboard = System.Text.Json.JsonSerializer.Deserialize<AdminDashboardDto>(jsonData);
                if (adminDashboard != null)
                {
                    GenerateAdminDashboardCSV(csv, adminDashboard, language);
                    return;
                }
            }
            catch { }
            
            try
            {
                var eventManagerDashboard = System.Text.Json.JsonSerializer.Deserialize<EventManagerDashboardDto>(jsonData);
                if (eventManagerDashboard != null)
                {
                    GenerateEventManagerDashboardCSV(csv, eventManagerDashboard, language);
                    return;
                }
            }
            catch { }
            
            // Fallback to generic
            GenerateGenericDataCSV(csv, data, language);
        }
        
        private void GenerateAdminDashboardCSV(System.Text.StringBuilder csv, AdminDashboardDto dashboard, Language language)
        {
            csv.AppendLine(LocalizationService.GetText("admin_dashboard", language));
            csv.AppendLine($"{LocalizationService.GetText("kpi", language)},{LocalizationService.GetText("current_value", language)},{LocalizationService.GetText("growth", language)}");
            
            csv.AppendLine($"{LocalizationService.GetText("total_users", language)},{dashboard.SystemOverview.TotalUsers},{dashboard.SystemOverview.Growth?.UsersGrowth:F1}%");
            csv.AppendLine($"{LocalizationService.GetText("total_events", language)},{dashboard.SystemOverview.TotalEvents},{dashboard.SystemOverview.Growth?.EventsGrowth:F1}%");
            csv.AppendLine($"{LocalizationService.GetText("active_events", language)},{dashboard.SystemOverview.ActiveEvents},N/A");
            csv.AppendLine($"{LocalizationService.GetText("total_revenue", language)},{dashboard.SystemOverview.TotalRevenue:F2},{dashboard.SystemOverview.Growth?.RevenueGrowth:F1}%");
            csv.AppendLine($"{LocalizationService.GetText("platform_revenue", language)},{dashboard.SystemOverview.PlatformRevenue:F2},N/A");
            csv.AppendLine($"{LocalizationService.GetText("pending_withdrawals", language)},{dashboard.SystemOverview.PendingWithdrawals:F2},N/A");
            
            if (dashboard.RecentActivities?.Any() == true)
            {
                csv.AppendLine();
                csv.AppendLine(LocalizationService.GetText("recent_activities", language));
                csv.AppendLine($"{LocalizationService.GetText("activity", language)},{LocalizationService.GetText("description", language)},{LocalizationService.GetText("timestamp", language)}");
                
                foreach (var activity in dashboard.RecentActivities.Take(5))
                {
                    csv.AppendLine($"{activity.ActivityType},\"{activity.Description}\",{activity.Timestamp:yyyy-MM-dd HH:mm}");
                }
            }
        }
        
        private void GenerateEventManagerDashboardCSV(System.Text.StringBuilder csv, EventManagerDashboardDto dashboard, Language language)
        {
            csv.AppendLine(LocalizationService.GetText("event_manager_dashboard", language));
            csv.AppendLine($"{LocalizationService.GetText("kpi", language)},{LocalizationService.GetText("value", language)}");
            
            // Overview data
            csv.AppendLine($"{LocalizationService.GetText("event_manager", language)},{dashboard.Overview.EventManagerName}");
            csv.AppendLine($"{LocalizationService.GetText("total_events", language)},{dashboard.Overview.TotalEvents}");
            csv.AppendLine($"{LocalizationService.GetText("active_events", language)},{dashboard.Overview.ActiveEvents}");
            csv.AppendLine($"{LocalizationService.GetText("completed_events", language)},{dashboard.Overview.CompletedEvents}");
            csv.AppendLine($"{LocalizationService.GetText("total_revenue", language)},{dashboard.Overview.TotalRevenue:F2}");
            csv.AppendLine($"{LocalizationService.GetText("available_balance", language)},{dashboard.Overview.AvailableBalance:F2}");
            
            // Financial data (lấy từ OverviewAllTime)
            var fin = dashboard.Financial?.OverviewAllTime ?? new EventManagerRevenueOverviewDto();
            csv.AppendLine($"{LocalizationService.GetText("today_revenue", language)},{fin.TotalRevenue:F2}"); // Có thể cần custom nếu muốn chia nhỏ theo ngày/tuần/tháng
            csv.AppendLine($"{LocalizationService.GetText("week_revenue", language)},{fin.TotalRevenue:F2}");
            csv.AppendLine($"{LocalizationService.GetText("month_revenue", language)},{fin.TotalRevenue:F2}");
            csv.AppendLine($"{LocalizationService.GetText("year_revenue", language)},{fin.TotalRevenue:F2}");
            
            // Ticket statistics (lấy từ OverviewAllTime)
            var ticket = dashboard.TicketStats?.OverviewAllTime ?? new EventManagerTicketStatsOverviewDto();
            csv.AppendLine($"{LocalizationService.GetText("total_tickets_created", language)},{ticket.TotalTicketsCreated}");
            csv.AppendLine($"{LocalizationService.GetText("total_tickets_sold", language)},{ticket.TotalTicketsSold}");
            csv.AppendLine($"{LocalizationService.GetText("ticket_sales_percentage", language)},{ticket.OverallSoldPercentage:F1}%");
            csv.AppendLine($"{LocalizationService.GetText("average_ticket_price", language)},{ticket.AverageTicketPrice:F2}");
            
            // Recent activities
            if (dashboard.RecentActivities?.Any() == true)
            {
                csv.AppendLine();
                csv.AppendLine(LocalizationService.GetText("recent_activities", language));
                csv.AppendLine($"{LocalizationService.GetText("activity", language)},{LocalizationService.GetText("description", language)},{LocalizationService.GetText("timestamp", language)}");
                
                foreach (var activity in dashboard.RecentActivities.Take(5))
                {
                    csv.AppendLine($"{activity.ActivityType},\"{activity.Description}\",{activity.Timestamp:yyyy-MM-dd HH:mm}");
                }
            }
        }
        
        private void GenerateUserAnalyticsCSV(System.Text.StringBuilder csv, object data, Language language)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            var userAnalytics = System.Text.Json.JsonSerializer.Deserialize<UserStatisticsDto>(jsonData);
            
            if (userAnalytics != null)
            {
                csv.AppendLine(LocalizationService.GetText("user_analytics", language));
                csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("value", language)}");
                
                if (userAnalytics.Growth != null)
                {
                    csv.AppendLine($"{LocalizationService.GetText("new_users_today", language)},{userAnalytics.Growth.NewUsersToday}");
                    csv.AppendLine($"{LocalizationService.GetText("new_users_this_week", language)},{userAnalytics.Growth.NewUsersThisWeek}");
                    csv.AppendLine($"{LocalizationService.GetText("new_users_this_month", language)},{userAnalytics.Growth.NewUsersThisMonth}");
                    csv.AppendLine($"{LocalizationService.GetText("new_users_this_year", language)},{userAnalytics.Growth.NewUsersThisYear}");
                    csv.AppendLine($"{LocalizationService.GetText("active_users", language)},{userAnalytics.Growth.ActiveUsers}");
                    csv.AppendLine($"{LocalizationService.GetText("inactive_users", language)},{userAnalytics.Growth.InactiveUsers}");
                }
                
                if (userAnalytics.Demographics?.UsersByGender?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("users_by_gender", language));
                    csv.AppendLine($"{LocalizationService.GetText("gender", language)},{LocalizationService.GetText("count", language)}");
                    
                    foreach (var gender in userAnalytics.Demographics.UsersByGender)
                    {
                        csv.AppendLine($"{gender.Key},{gender.Value}");
                    }
                }
                
                if (userAnalytics.Demographics?.UsersByAgeGroup?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("users_by_age", language));
                    csv.AppendLine($"{LocalizationService.GetText("age_group", language)},{LocalizationService.GetText("count", language)}");
                    
                    foreach (var age in userAnalytics.Demographics.UsersByAgeGroup)
                    {
                        csv.AppendLine($"{age.Key},{age.Value}");
                    }
                }
            }
        }
        
        private void GenerateEventAnalyticsCSV(System.Text.StringBuilder csv, object data, Language language)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            var eventAnalytics = System.Text.Json.JsonSerializer.Deserialize<EventStatisticsDto>(jsonData);
            
            if (eventAnalytics != null)
            {
                csv.AppendLine(LocalizationService.GetText("event_analytics", language));
                csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("value", language)}");
                
                if (eventAnalytics.Overview != null)
                {
                    csv.AppendLine($"{LocalizationService.GetText("total_events", language)},{eventAnalytics.Overview.TotalEvents}");
                    csv.AppendLine($"{LocalizationService.GetText("upcoming_events", language)},{eventAnalytics.Overview.UpcomingEvents}");
                    csv.AppendLine($"{LocalizationService.GetText("ongoing_events", language)},{eventAnalytics.Overview.OngoingEvents}");
                    csv.AppendLine($"{LocalizationService.GetText("completed_events", language)},{eventAnalytics.Overview.CompletedEvents}");
                }
                
                if (eventAnalytics.EventsByStatus?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("events_by_status", language));
                    csv.AppendLine($"{LocalizationService.GetText("status", language)},{LocalizationService.GetText("count", language)},{LocalizationService.GetText("percentage", language)}");
                    
                    foreach (var status in eventAnalytics.EventsByStatus)
                    {
                        csv.AppendLine($"{status.Status},{status.Count},{status.Percentage:F1}%");
                    }
                }
                
                if (eventAnalytics.TopPerformingEvents?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("top_performing_events", language));
                    csv.AppendLine($"{LocalizationService.GetText("event_name", language)},{LocalizationService.GetText("revenue", language)},{LocalizationService.GetText("tickets_sold", language)}");
                    
                    foreach (var evt in eventAnalytics.TopPerformingEvents.Take(3))
                    {
                        csv.AppendLine($"\"{evt.EventName}\",{evt.Revenue:F2},{evt.TicketsSold}");
                    }
                }
            }
        }
        
        private void GenerateFinancialAnalyticsCSV(System.Text.StringBuilder csv, object data, Language language)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            var financialData = System.Text.Json.JsonSerializer.Deserialize<FinancialOverviewDto>(jsonData);
            
            if (financialData != null)
            {
                csv.AppendLine(LocalizationService.GetText("financial_analytics", language));
                csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("value", language)}");
                
                csv.AppendLine($"{LocalizationService.GetText("today_revenue", language)},{financialData.TodayRevenue:F2}");
                csv.AppendLine($"{LocalizationService.GetText("week_revenue", language)},{financialData.WeekRevenue:F2}");
                csv.AppendLine($"{LocalizationService.GetText("month_revenue", language)},{financialData.MonthRevenue:F2}");
                csv.AppendLine($"{LocalizationService.GetText("year_revenue", language)},{financialData.YearRevenue:F2}");
                
                if (financialData.WithdrawalStats != null)
                {
                    csv.AppendLine($"{LocalizationService.GetText("total_withdrawals", language)},{financialData.WithdrawalStats.TotalWithdrawn:F2}");
                    csv.AppendLine($"{LocalizationService.GetText("pending_withdrawals", language)},{financialData.WithdrawalStats.PendingAmount:F2}");
                }
                
                if (financialData.PlatformFees != null)
                {
                    csv.AppendLine($"{LocalizationService.GetText("platform_fees", language)},{financialData.PlatformFees.TotalCollected:F2}");
                }
                
                if (financialData.RevenueTimeline?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("revenue_timeline", language));
                    csv.AppendLine($"{LocalizationService.GetText("period", language)},{LocalizationService.GetText("revenue", language)}");
                    
                    foreach (var timeline in financialData.RevenueTimeline)
                    {
                        csv.AppendLine($"{timeline.PeriodLabel},{timeline.Revenue:F2}");
                    }
                }
            }
        }

        private void GenerateNewsAnalyticsCSV(System.Text.StringBuilder csv, object data, Language language)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            var newsAnalytics = System.Text.Json.JsonSerializer.Deserialize<NewsStatisticsDto>(jsonData);

            if (newsAnalytics != null)
            {
                csv.AppendLine(LocalizationService.GetText("news_analytics", language));
                csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("value", language)}");

                if (newsAnalytics.Overview != null)
                {
                    csv.AppendLine($"{LocalizationService.GetText("total_news", language)},{newsAnalytics.Overview.TotalNews}");
                    csv.AppendLine($"{LocalizationService.GetText("news_today", language)},{newsAnalytics.Overview.NewsToday}");
                    csv.AppendLine($"{LocalizationService.GetText("news_this_week", language)},{newsAnalytics.Overview.NewsThisWeek}");
                    csv.AppendLine($"{LocalizationService.GetText("news_this_month", language)},{newsAnalytics.Overview.NewsThisMonth}");
                    csv.AppendLine($"{LocalizationService.GetText("pending_news", language)},{newsAnalytics.Overview.PendingNews}");
                    csv.AppendLine($"{LocalizationService.GetText("approved_news", language)},{newsAnalytics.Overview.ApprovedNews}");
                    csv.AppendLine($"{LocalizationService.GetText("rejected_news", language)},{newsAnalytics.Overview.RejectedNews}");
                    csv.AppendLine($"{LocalizationService.GetText("visible_news", language)},{newsAnalytics.Overview.VisibleNews}");
                    csv.AppendLine($"{LocalizationService.GetText("hidden_news", language)},{newsAnalytics.Overview.HiddenNews}");
                }

                if (newsAnalytics.NewsByStatus?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("news_by_status", language));
                    csv.AppendLine($"{LocalizationService.GetText("status", language)},{LocalizationService.GetText("count", language)},{LocalizationService.GetText("percentage", language)}");
                    
                    foreach (var status in newsAnalytics.NewsByStatus)
                    {
                        csv.AppendLine($"{status.Status},{status.Count},{status.Percentage:F1}%");
                    }
                }

                if (newsAnalytics.RecentNews?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("recent_news", language));
                    csv.AppendLine($"{LocalizationService.GetText("news_title", language)},{LocalizationService.GetText("event_name", language)},{LocalizationService.GetText("author_name", language)},{LocalizationService.GetText("status", language)}");
                    
                    foreach (var news in newsAnalytics.RecentNews.Take(5))
                    {
                        csv.AppendLine($"\"{news.NewsTitle}\",\"{news.EventName}\",\"{news.AuthorName}\",{news.Status}");
                    }
                }

                if (newsAnalytics.NewsByEvent?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("news_by_event", language));
                    csv.AppendLine($"{LocalizationService.GetText("event_name", language)},{LocalizationService.GetText("news_count", language)},{LocalizationService.GetText("approved_count", language)},{LocalizationService.GetText("pending_count", language)}");
                    
                    foreach (var eventNews in newsAnalytics.NewsByEvent.Take(5))
                    {
                        csv.AppendLine($"\"{eventNews.EventName}\",{eventNews.NewsCount},{eventNews.ApprovedCount},{eventNews.PendingCount}");
                    }
                }

                if (newsAnalytics.NewsByAuthor?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("news_by_author", language));
                    csv.AppendLine($"{LocalizationService.GetText("author_name", language)},{LocalizationService.GetText("total_news", language)},{LocalizationService.GetText("approved_news", language)},{LocalizationService.GetText("approval_rate", language)}");
                    
                    foreach (var authorNews in newsAnalytics.NewsByAuthor.Take(5))
                    {
                        csv.AppendLine($"\"{authorNews.AuthorName}\",{authorNews.TotalNews},{authorNews.ApprovedNews},{authorNews.ApprovalRate:F1}%");
                    }
                }

                if (newsAnalytics.ApprovalMetrics != null)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("news_approval_metrics", language));
                    csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("count", language)}");
                    
                    csv.AppendLine($"{LocalizationService.GetText("pending_approvals", language)},{newsAnalytics.ApprovalMetrics.PendingApprovals}");
                    csv.AppendLine($"{LocalizationService.GetText("approved_today", language)},{newsAnalytics.ApprovalMetrics.ApprovedToday}");
                    csv.AppendLine($"{LocalizationService.GetText("rejected_today", language)},{newsAnalytics.ApprovalMetrics.RejectedToday}");
                    csv.AppendLine($"{LocalizationService.GetText("approved_this_week", language)},{newsAnalytics.ApprovalMetrics.ApprovedThisWeek}");
                    csv.AppendLine($"{LocalizationService.GetText("rejected_this_week", language)},{newsAnalytics.ApprovalMetrics.RejectedThisWeek}");
                    csv.AppendLine($"{LocalizationService.GetText("approval_rate", language)},{newsAnalytics.ApprovalMetrics.ApprovalRate:F1}%");
                }

                if (newsAnalytics.GrowthTrend?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine(LocalizationService.GetText("news_growth_trend", language));
                    csv.AppendLine($"{LocalizationService.GetText("period", language)},{LocalizationService.GetText("new_news", language)},{LocalizationService.GetText("total_news", language)}");
                    
                    foreach (var trend in newsAnalytics.GrowthTrend.Take(5))
                    {
                        csv.AppendLine($"{trend.PeriodLabel},{trend.NewNews},{trend.TotalNews}");
                    }
                }
            }
        }
        
        #region EventManager-Specific CSV Generation Methods
        
        private void GenerateEventManagerRevenueCSV(System.Text.StringBuilder csv, object data, Language language, string eventManagerName)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            
            try
            {
                // Try to deserialize as List<RevenueByEventDto> first (GetEventManagerRevenueAsync result)
                var revenueByEvents = System.Text.Json.JsonSerializer.Deserialize<List<RevenueByEventDto>>(jsonData);
                if (revenueByEvents != null && revenueByEvents.Any())
                {
                    csv.AppendLine($"{LocalizationService.GetText("revenue_by_event", language)} - {eventManagerName}");
                    csv.AppendLine($"{LocalizationService.GetText("event_name", language)},{LocalizationService.GetText("gross_revenue", language)},{LocalizationService.GetText("net_revenue", language)},{LocalizationService.GetText("tickets_sold", language)},{LocalizationService.GetText("event_date", language)},{LocalizationService.GetText("status", language)}");
                    
                    decimal totalGross = 0, totalNet = 0;
                    int totalTickets = 0;
                    
                    foreach (var revenue in revenueByEvents)
                    {
                        var statusText = GetEventStatusText(revenue.Status, language);
                        csv.AppendLine($"\"{revenue.EventName}\",{revenue.Revenue:F2},{revenue.NetRevenue:F2},{revenue.TicketsSold},{revenue.EventDate:yyyy-MM-dd},{statusText}");
                        
                        totalGross += revenue.Revenue;
                        totalNet += revenue.NetRevenue;
                        totalTickets += revenue.TicketsSold;
                    }
                    
                    csv.AppendLine();
                    csv.AppendLine($"=== {LocalizationService.GetText("summary", language)} ===");
                    csv.AppendLine($"{LocalizationService.GetText("total_gross_revenue", language)},{totalGross:F2}");
                    csv.AppendLine($"{LocalizationService.GetText("total_net_revenue", language)},{totalNet:F2}");
                    csv.AppendLine($"{LocalizationService.GetText("total_tickets_sold", language)},{totalTickets}");
                    csv.AppendLine($"{LocalizationService.GetText("platform_fee", language)},{totalGross - totalNet:F2}");
                    csv.AppendLine($"{LocalizationService.GetText("average_revenue_per_event", language)},{(revenueByEvents.Count > 0 ? totalGross / revenueByEvents.Count : 0):F2}");
                    return;
                }
            }
            catch { }
            
            try
            {
                // Try EventManagerFinancialDto format
                var financialData = System.Text.Json.JsonSerializer.Deserialize<EventManagerFinancialDto>(jsonData);
                if (financialData != null)
                {
                    csv.AppendLine($"{LocalizationService.GetText("financial_overview", language)} - {eventManagerName}");
                    csv.AppendLine($"{LocalizationService.GetText("period", language)},{LocalizationService.GetText("revenue", language)}");
                    
                    csv.AppendLine($"{LocalizationService.GetText("today", language)},{financialData.TodayRevenue:F2}");
                    csv.AppendLine($"{LocalizationService.GetText("this_week", language)},{financialData.WeekRevenue:F2}");
                    csv.AppendLine($"{LocalizationService.GetText("this_month", language)},{financialData.MonthRevenue:F2}");
                    csv.AppendLine($"{LocalizationService.GetText("this_year", language)},{financialData.YearRevenue:F2}");
                    
                    if (financialData.RevenueByEvent?.Any() == true)
                    {
                        csv.AppendLine();
                        csv.AppendLine($"{LocalizationService.GetText("revenue_by_event", language)}");
                        csv.AppendLine($"{LocalizationService.GetText("event_name", language)},{LocalizationService.GetText("revenue", language)},{LocalizationService.GetText("tickets_sold", language)}");
                        
                        foreach (var evt in financialData.RevenueByEvent.Take(10))
                        {
                            csv.AppendLine($"\"{evt.EventName}\",{evt.Revenue:F2},{evt.TicketsSold}");
                        }
                    }
                    return;
                }
            }
            catch { }
            
            // Fallback to generic
            GenerateEventManagerGenericCSV(csv, data, language, eventManagerName);
        }
        
        private void GenerateEventManagerTicketCSV(System.Text.StringBuilder csv, object data, Language language, string eventManagerName)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            var ticketData = System.Text.Json.JsonSerializer.Deserialize<TicketStatisticsDto>(jsonData);
            
            if (ticketData != null)
            {
                csv.AppendLine($"{LocalizationService.GetText("ticket_statistics", language)} - {eventManagerName}");
                csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("value", language)},{LocalizationService.GetText("percentage", language)}");
                
                csv.AppendLine($"{LocalizationService.GetText("total_tickets_created", language)},{ticketData.TotalTicketsCreated},100%");
                csv.AppendLine($"{LocalizationService.GetText("total_tickets_sold", language)},{ticketData.TotalTicketsSold},{ticketData.OverallSoldPercentage:F1}%");
                csv.AppendLine($"{LocalizationService.GetText("tickets_available", language)},{ticketData.TotalTicketsCreated - ticketData.TotalTicketsSold},{(100 - ticketData.OverallSoldPercentage):F1}%");
                csv.AppendLine($"{LocalizationService.GetText("conversion_rate", language)},{ticketData.OverallSoldPercentage:F1}%,N/A");
                csv.AppendLine($"{LocalizationService.GetText("average_ticket_price", language)},{ticketData.AverageTicketPrice:F2},N/A");
                
                if (ticketData.SalesTrend?.Any() == true)
                {
                    csv.AppendLine();
                    csv.AppendLine($"{LocalizationService.GetText("sales_performance", language)}");
                    csv.AppendLine($"{LocalizationService.GetText("period", language)},{LocalizationService.GetText("tickets_sold", language)},{LocalizationService.GetText("revenue", language)}");
                    
                    foreach (var trend in ticketData.SalesTrend.Take(5))
                    {
                        csv.AppendLine($"{trend.PeriodLabel},{trend.TicketsSold},{trend.Revenue:F2}");
                    }
                }
                
                csv.AppendLine();
                csv.AppendLine($"=== {LocalizationService.GetText("performance_summary", language)} ===");
                csv.AppendLine($"{LocalizationService.GetText("total_revenue_from_tickets", language)},{ticketData.TotalTicketsSold * ticketData.AverageTicketPrice:F2}");
                csv.AppendLine($"{LocalizationService.GetText("average_tickets_per_event", language)},{(ticketData.TotalTicketsCreated > 0 ? ticketData.TotalTicketsCreated : 0)}");
            }
            else
            {
                GenerateEventManagerGenericCSV(csv, data, language, eventManagerName);
            }
        }
        
        private void GenerateEventManagerSpecificDashboardCSV(System.Text.StringBuilder csv, object data, Language language)
        {
            var jsonData = System.Text.Json.JsonSerializer.Serialize(data);
            var dashboard = System.Text.Json.JsonSerializer.Deserialize<EventManagerDashboardDto>(jsonData);
            
            if (dashboard != null)
            {
                csv.AppendLine($"{LocalizationService.GetText("comprehensive_dashboard", language)} - {dashboard.Overview.EventManagerName}");
                csv.AppendLine();
                
                // Overview Section
                csv.AppendLine($"=== {LocalizationService.GetText("overview", language)} ===");
                csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("value", language)}");
                csv.AppendLine($"{LocalizationService.GetText("total_events", language)},{dashboard.Overview.TotalEvents}");
                csv.AppendLine($"{LocalizationService.GetText("active_events", language)},{dashboard.Overview.ActiveEvents}");
                csv.AppendLine($"{LocalizationService.GetText("completed_events", language)},{dashboard.Overview.CompletedEvents}");
                csv.AppendLine($"{LocalizationService.GetText("total_revenue", language)},{dashboard.Overview.TotalRevenue:F2}");
                csv.AppendLine($"{LocalizationService.GetText("available_balance", language)},{dashboard.Overview.AvailableBalance:F2}");
                csv.AppendLine($"{LocalizationService.GetText("total_tickets_sold", language)},{dashboard.Overview.TotalTicketsSold}");
                csv.AppendLine($"{LocalizationService.GetText("total_attendees", language)},{dashboard.Overview.TotalAttendees}");
                csv.AppendLine();
                
                // Financial Performance
                csv.AppendLine($"=== {LocalizationService.GetText("financial_performance", language)} ===");
                csv.AppendLine($"{LocalizationService.GetText("period", language)},{LocalizationService.GetText("revenue", language)}");
                var fin = dashboard.Financial?.OverviewAllTime ?? new EventManagerRevenueOverviewDto();
                csv.AppendLine($"{LocalizationService.GetText("today", language)},{fin.TotalRevenue:F2}");
                csv.AppendLine($"{LocalizationService.GetText("this_week", language)},{fin.TotalRevenue:F2}");
                csv.AppendLine($"{LocalizationService.GetText("this_month", language)},{fin.TotalRevenue:F2}");
                csv.AppendLine($"{LocalizationService.GetText("this_year", language)},{fin.TotalRevenue:F2}");
                csv.AppendLine();
                
                // Ticket Performance
                csv.AppendLine($"=== {LocalizationService.GetText("ticket_performance", language)} ===");
                csv.AppendLine($"{LocalizationService.GetText("metric", language)},{LocalizationService.GetText("value", language)}");
                var ticket = dashboard.TicketStats?.OverviewAllTime ?? new EventManagerTicketStatsOverviewDto();
                csv.AppendLine($"{LocalizationService.GetText("tickets_created", language)},{ticket.TotalTicketsCreated}");
                csv.AppendLine($"{LocalizationService.GetText("tickets_sold", language)},{ticket.TotalTicketsSold}");
                csv.AppendLine($"{LocalizationService.GetText("sell_through_rate", language)},{ticket.OverallSoldPercentage:F1}%");
                csv.AppendLine($"{LocalizationService.GetText("average_price", language)},{ticket.AverageTicketPrice:F2}");
                csv.AppendLine();
                
                // Upcoming Events
                if (dashboard.UpcomingEvents?.Any() == true)
                {
                    csv.AppendLine($"=== {LocalizationService.GetText("upcoming_events", language)} ===");
                    csv.AppendLine($"{LocalizationService.GetText("event_name", language)},{LocalizationService.GetText("event_date", language)},{LocalizationService.GetText("tickets_sold", language)},{LocalizationService.GetText("revenue", language)},{LocalizationService.GetText("days_until_event", language)}");
                    
                    foreach (var evt in dashboard.UpcomingEvents.Take(5))
                    {
                        csv.AppendLine($"\"{evt.EventName}\",{evt.EventDate:yyyy-MM-dd},{evt.TicketsSold},{evt.Revenue:F2},{evt.DaysUntilEvent}");
                    }
                    csv.AppendLine();
                }
                
                // Recent Activities
                if (dashboard.RecentActivities?.Any() == true)
                {
                    csv.AppendLine($"=== {LocalizationService.GetText("recent_activities", language)} ===");
                    csv.AppendLine($"{LocalizationService.GetText("activity", language)},{LocalizationService.GetText("description", language)},{LocalizationService.GetText("timestamp", language)}");
                    
                    foreach (var activity in dashboard.RecentActivities.Take(5))
                    {
                        csv.AppendLine($"{activity.ActivityType},\"{activity.Description}\",{activity.Timestamp:yyyy-MM-dd HH:mm}");
                    }
                }
            }
            else
            {
                csv.AppendLine($"{LocalizationService.GetText("error_parsing_dashboard", language)}");
            }
        }
        
        private void GenerateEventManagerGenericCSV(System.Text.StringBuilder csv, object data, Language language, string eventManagerName)
        {
            csv.AppendLine($"{LocalizationService.GetText("generic_data_export", language)} - {eventManagerName}");
            csv.AppendLine($"{LocalizationService.GetText("note", language)},{LocalizationService.GetText("raw_data_format", language)}");
            csv.AppendLine();
            
            try
            {
                var jsonString = System.Text.Json.JsonSerializer.Serialize(data, new System.Text.Json.JsonSerializerOptions 
                { 
                    WriteIndented = true 
                });
                
                // Convert JSON to simple key-value pairs for CSV
                var lines = jsonString.Split('\n');
                foreach (var line in lines.Take(50)) // Limit to first 50 lines
                {
                    var trimmed = line.Trim();
                    if (!string.IsNullOrEmpty(trimmed) && !trimmed.StartsWith("{") && !trimmed.StartsWith("}"))
                    {
                        csv.AppendLine($"Data,\"{trimmed.Replace("\"", "\"\"")}\"");
                    }
                }
            }
            catch (Exception ex)
            {
                csv.AppendLine($"{LocalizationService.GetText("error", language)},\"{ex.Message}\"");
            }
        }
        
        private string GetEventStatusText(EventStatus status, Language language)
        {
            return status switch
            {
                EventStatus.Draft => LocalizationService.GetText("draft", language),
                EventStatus.PendingApproval => LocalizationService.GetText("pending_approval", language),
                EventStatus.Approved => LocalizationService.GetText("approved", language),
                EventStatus.Active => LocalizationService.GetText("active", language),
                EventStatus.Completed => LocalizationService.GetText("completed", language),
                EventStatus.Cancelled => LocalizationService.GetText("cancelled", language),
                EventStatus.Rejected => LocalizationService.GetText("rejected", language),
                _ => LocalizationService.GetText("unknown", language)
            };
        }
        
        #endregion
        
        private void GenerateGenericDataCSV(System.Text.StringBuilder csv, object data, Language language)
        {
            csv.AppendLine(LocalizationService.GetText("raw_data", language));
            csv.AppendLine($"{LocalizationService.GetText("field", language)},{LocalizationService.GetText("value", language)}");
            
            var jsonString = System.Text.Json.JsonSerializer.Serialize(data, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            var lines = jsonString.Split('\n');
            
                            foreach (var line in lines.Take(10)) // Limit to first 10 lines
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    var cleanLine = line.Trim().Replace("\"", "").Replace(",", ";");
                    csv.AppendLine($"{LocalizationService.GetText("data", language)},\"{cleanLine}\"");
                }
            }
        }
        
        private GrowthMetricsDto CalculateGrowthMetrics(SystemOverviewDto current, SystemOverviewDto previous)
        {
            return new GrowthMetricsDto
            {
                UsersGrowth = CalculatePercentageChange(current.TotalUsers, previous.TotalUsers),
                EventsGrowth = CalculatePercentageChange(current.TotalEvents, previous.TotalEvents),
                RevenueGrowth = CalculatePercentageChange(current.TotalRevenue, previous.TotalRevenue),
                TicketsGrowth = CalculatePercentageChange(current.TotalTicketsSold, previous.TotalTicketsSold)
            };
        }
        
        private decimal CalculatePercentageChange(decimal current, decimal previous)
        {
            if (previous == 0) return current > 0 ? 100 : 0;
            return Math.Round(((current - previous) / previous) * 100, 2);
        }
        
        private decimal CalculatePercentageChange(int current, int previous)
        {
            if (previous == 0) return current > 0 ? 100 : 0;
            return Math.Round(((decimal)(current - previous) / previous) * 100, 2);
        }
        
        public async Task<bool> IsEventManagerAuthorizedForEventAsync(string eventManagerId, Guid eventId)
        {
            return await _repository.IsEventManagerAuthorizedForEventAsync(eventManagerId, eventId);
        }

        public async Task<string> GetUserIdAsync(string eventManagerId)
        {
            return await _repository.GetUserIdAsync(eventManagerId);
        }

        public async Task<ApiResponse<EventManagerStaticNewsAnalyticsDto>> GetEventManagerStaticNewsAsync(string eventManagerId, AnalyticsFilterDto filter)
        {
            try
            {
                if (filter == null)
                {
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Today)
                {
                    filter.GroupBy = GroupBy.Hour;
                }
                else if (filter.Period == TimePeriod.ThisWeek)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last7Days)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Week)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Month)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Year)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy == GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Month;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy != GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else
                {
                    // If no valid period or group by is set, default to Last30Days and GroupBy.Day
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                var result = await _repository.GetEventManagerStaticNewsAsync(eventManagerId, startDate, endDate, filter.GroupBy);
                return ApiResponse<EventManagerStaticNewsAnalyticsDto>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<EventManagerStaticNewsAnalyticsDto>.Fail(500, "An error occurred while retrieving static news analytics.");
            }
        }

        public async Task<ApiResponse<EventManagerCheckInAnalyticsDto>> GetEventManagerCheckInAnalyticsAsync(string eventManagerId, AnalyticsFilterDto filter)
        {
            try
            {
                if (filter == null)
                {
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Today)
                {
                    filter.GroupBy = GroupBy.Hour;
                }
                else if (filter.Period == TimePeriod.ThisWeek)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.ThisMonth && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.ThisYear && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last7Days)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Day;
                }
                else if (filter.Period == TimePeriod.Last30Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.Last365Days && filter.GroupBy != GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Week)
                {
                    filter.GroupBy = GroupBy.Week;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Month)
                {
                    filter.GroupBy = GroupBy.Month;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Year)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.AllTime && filter.GroupBy == GroupBy.Day)
                {
                    filter.GroupBy = GroupBy.Year;
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy == GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Month;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else if (filter.Period == TimePeriod.Custom && filter.GroupBy != GroupBy.Day)
                {
                    var (startDateTemp, endDateTemp) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                    if (startDateTemp == endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Hour;
                    }
                    else if (startDateTemp.AddDays(7) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Day;
                    }
                    else if (startDateTemp.AddMonths(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else if (startDateTemp.AddYears(1) >= endDateTemp)
                    {
                        filter.GroupBy = GroupBy.Week;
                    }
                    else
                    {
                        filter.GroupBy = GroupBy.Year;
                    }
                }
                else
                {
                    // If no valid period or group by is set, default to Last30Days and GroupBy.Day
                    filter.Period = TimePeriod.Last30Days;
                    filter.GroupBy = GroupBy.Day;
                }
                var (startDate, endDate) = DateRangeUtils.GetDateRange(filter.Period, filter.CustomStartDate, filter.CustomEndDate);
                var result = await _repository.GetEventManagerCheckInAnalyticsAsync(eventManagerId, startDate, endDate, filter.GroupBy);
                return ApiResponse<EventManagerCheckInAnalyticsDto>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<EventManagerCheckInAnalyticsDto>.Fail(500, "An error occurred while retrieving check-in analytics.");
            }
        }

        public async Task<ApiResponse<EventManagerEventsDto>> GetEventManagerEventsAsync(string eventManagerId)
        {
            try
            {
                var result = await _repository.GetEventManagerEventsAsync(eventManagerId);
                return ApiResponse<EventManagerEventsDto>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<EventManagerEventsDto>.Fail(500, "An error occurred while retrieving event list.");
            }
        }

        public async Task<ApiResponse<EventStatisticsByEventIdDto>> GetEventStatisticsByEventIdAsync(string eventManagerId, Guid eventId)
        {
            try
            {
                var result = await _repository.GetEventStatisticsByEventIdAsync(eventManagerId, eventId);
                return ApiResponse<EventStatisticsByEventIdDto>.Success(result);
            }
            catch (Exception ex)
            {
                return ApiResponse<EventStatisticsByEventIdDto>.Fail(500, "An error occurred while retrieving event statistics.");
            }
        }

        public async Task<ApiResponse<byte[]>> ExportAllDataToExcelAsync(Language language = Language.Default)
        {
            try
            {
                var allData = await _repository.GetAllDataForExportAsync();
                
                if (allData == null || allData.Count == 0)
                {
                    return ApiResponse<byte[]>.Fail(404, "No data found for export.");
                }

                // Generate Excel file with multiple sheets
                var excelBytes = GenerateExcelFile(allData, language);
                
                return ApiResponse<byte[]>.Success(excelBytes);
            }
            catch (Exception ex)
            {
                return ApiResponse<byte[]>.Fail(500, $"An error occurred while exporting all data: {ex.Message}");
            }
        }

        public async Task<ApiResponse<byte[]>> ExportAllEventManagerDataToExcelAsync(string eventManagerId, Language language = Language.Default)
        {
            try
            {
                var eventManagerData = await _repository.GetEventManagerDataForExportAsync(eventManagerId);
                
                if (eventManagerData == null || eventManagerData.Count == 0)
                {
                    return ApiResponse<byte[]>.Fail(404, "No data found for this EventManager.");
                }

                // Generate Excel file with multiple sheets
                var excelBytes = GenerateExcelFile(eventManagerData, language);
                
                return ApiResponse<byte[]>.Success(excelBytes);
            }
            catch (Exception ex)
            {
                return ApiResponse<byte[]>.Fail(500, $"An error occurred while exporting EventManager data: {ex.Message}");
            }
        }

        private byte[] GenerateExcelFile(Dictionary<string, object> allData, Language language)
        {
            // Set EPPlus license context to NonCommercial to avoid license issues
            OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;
            
            using (var package = new OfficeOpenXml.ExcelPackage())
            {
                foreach (var kvp in allData)
                {
                    var sheetName = kvp.Key;
                    var data = kvp.Value;

                    if (data is System.Collections.IEnumerable enumerable)
                    {
                        var worksheet = package.Workbook.Worksheets.Add(sheetName);
                        
                        // Get the first item to determine columns
                        var firstItem = enumerable.Cast<object>().FirstOrDefault();
                        if (firstItem != null)
                        {
                            List<string> headers = new List<string>();
                            List<List<string>> rows = new List<List<string>>();

                            if (firstItem is MongoDB.Bson.BsonDocument bsonDoc)
                            {
                                // Handle MongoDB BsonDocument
                                headers = bsonDoc.Names.ToList();
                                
                                foreach (var item in enumerable.Cast<MongoDB.Bson.BsonDocument>())
                                {
                                    var row = new List<string>();
                                    foreach (var header in headers)
                                    {
                                        var value = item.Contains(header) ? item[header]?.ToString() ?? "" : "";
                                        row.Add(value);
                                    }
                                    rows.Add(row);
                                }
                            }
                            else
                            {
                                // Handle regular objects
                                var properties = firstItem.GetType().GetProperties();
                                headers = properties.Select(p => p.Name).ToList();
                                
                                foreach (var item in enumerable)
                                {
                                    var row = new List<string>();
                                    foreach (var property in properties)
                                    {
                                        var value = property.GetValue(item);
                                        row.Add(value?.ToString() ?? "");
                                    }
                                    rows.Add(row);
                                }
                            }

                            // Add headers
                            for (int i = 0; i < headers.Count; i++)
                            {
                                worksheet.Cells[1, i + 1].Value = headers[i];
                                worksheet.Cells[1, i + 1].Style.Font.Bold = true;
                            }

                            // Add data
                            for (int row = 0; row < rows.Count; row++)
                            {
                                for (int col = 0; col < rows[row].Count; col++)
                                {
                                    worksheet.Cells[row + 2, col + 1].Value = rows[row][col];
                                }
                            }

                            // Auto-fit columns
                            worksheet.Cells.AutoFitColumns();
                        }
                    }
                }

                return package.GetAsByteArray();
            }
        }
    }
} 