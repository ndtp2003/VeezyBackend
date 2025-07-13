using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using MongoDB.Bson;
using AnalyticsService.Application.Interfaces;
using AnalyticsService.Application.DTOs.Responses;
using AnalyticsService.Application.DTOs.Requests;
using SharedPref.Enums;
using SharedPref.Utils;

namespace AnalyticsService.Infrastructure.Repositories
{
    public class AnalyticsRepository : IAnalyticsRepository
    {
        private readonly MongoDbContext _context;

        public AnalyticsRepository(MongoDbContext context)
        {
            _context = context;
        }

        #region System Overview

        public async Task<SystemOverviewDto> GetSystemOverviewAsync(DateTime startDate, DateTime endDate)
        {
            var totalUsers = await _context.Users.CountDocumentsAsync(Builders<User>.Filter.Empty);
            var totalEvents = await _context.Events.CountDocumentsAsync(Builders<Event>.Filter.Empty);
            
            // Get revenue from ticket orders
            var paymentFilter = Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                Builders<Payment>.Filter.Lte(p => p.PaidAt, endDate),
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
            );
            
            var payments = await _context.Payments.Find(paymentFilter).ToListAsync();
            var totalRevenue = payments.Sum(p => p.Amount);
            
            // Get ticket count from orders that have successful payments
            var orderIds = payments.Select(p => p.OrderId).ToList();
            var orderFilter = Builders<TicketOrder>.Filter.In(o => o.OrderId, orderIds);
            var ticketOrders = await _context.TicketOrders.Find(orderFilter).ToListAsync();
            var totalTickets = ticketOrders.Sum(t => t.Items.Sum(i => i.Quantity));
            var platformRevenue = totalRevenue * 0.01m;

            return new SystemOverviewDto
            {
                TotalUsers = (int)totalUsers,
                TotalEvents = (int)totalEvents,
                TotalTicketsSold = totalTickets,
                TotalRevenue = totalRevenue,
                PlatformRevenue = platformRevenue,
                PendingWithdrawals = 0,
                PendingEventApprovals = 0,
                ActiveEvents = 0,
                CompletedEvents = 0
            };
        }

        public async Task<List<RevenueByPeriodDto>> GetRevenueTimelineAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var paymentFilter = Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                Builders<Payment>.Filter.Lte(p => p.PaidAt, endDate),
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
            );
            
            var payments = await _context.Payments.Find(paymentFilter).ToListAsync();
            
            return payments
                .Where(p => p.PaidAt.HasValue)
                .GroupBy(p => p.PaidAt!.Value.Date)
                .Select(g => new RevenueByPeriodDto
                {
                    Period = g.Key,
                    Revenue = g.Sum(p => p.Amount),
                    PlatformFee = g.Sum(p => p.Amount) * 0.01m,
                    TransactionCount = g.Count(),
                    PeriodLabel = g.Key.ToString("MMM dd")
                })
                .OrderBy(r => r.Period)
                .ToList();
        }

        #endregion

        #region Event Manager Analytics

        public async Task<EventManagerOverviewDto> GetEventManagerOverviewAsync(string eventManagerId, DateTime startDate, DateTime endDate)
        {
            // ONLY get events they created (not co-managed events)
            var events = await _context.Events
                .Find(e => e.CreatedBy == eventManagerId)
                .ToListAsync();
                
            var eventIds = events.Select(e => e.EventId.ToString()).ToList();
            
            var ticketFilter = Builders<TicketOrder>.Filter.In(t => t.EventId, eventIds);
            var ticketOrders = await _context.TicketOrders.Find(ticketFilter).ToListAsync();
            
            // Get successful payments for these orders
            var orderIds = ticketOrders.Select(t => t.OrderId).ToList();
            var paymentFilter = Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.In(p => p.OrderId, orderIds),
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
            );
            var payments = await _context.Payments.Find(paymentFilter).ToListAsync();
            
            var paidOrderIds = payments.Select(p => p.OrderId).ToList();
            
            return new EventManagerOverviewDto
            {
                EventManagerId = Guid.Parse(eventManagerId),
                EventManagerName = await GetEventManagerNameAsync(eventManagerId),
                TotalEvents = events.Count,
                ActiveEvents = events.Count(e => e.IsActive && !e.IsCancelled),
                CompletedEvents = events.Count(e => e.EndAt < DateTime.UtcNow && !e.IsCancelled),
                TotalTicketsSold = ticketOrders.Where(t => paidOrderIds.Contains(t.OrderId)).Sum(t => t.Items.Sum(i => i.Quantity)),
                TotalAttendees = ticketOrders.Where(t => paidOrderIds.Contains(t.OrderId)).Sum(t => t.Items.Sum(i => i.Quantity)),
                TotalRevenue = payments.Sum(p => p.Amount),
                AvailableBalance = payments.Sum(p => p.Amount) * 0.99m
            };
        }

        public async Task<List<RevenueByEventDto>> GetEventManagerRevenueAsync(string eventManagerId, DateTime startDate, DateTime endDate)
        {
            // ONLY get events they created (not co-managed events)
            var events = await _context.Events
                .Find(e => e.CreatedBy == eventManagerId)
                .ToListAsync();
                
            var result = new List<RevenueByEventDto>();
            
            foreach (var eventEntity in events)
            {
                var ticketOrders = await _context.TicketOrders
                    .Find(t => t.EventId == eventEntity.EventId.ToString())
                    .ToListAsync();
                    
                var eventOrderIds = ticketOrders.Select(t => t.OrderId).ToList();
                var eventPayments = await _context.Payments
                    .Find(p => eventOrderIds.Contains(p.OrderId) && p.PaymentStatus == PaymentStatus.Success)
                    .ToListAsync();
                    
                var revenue = eventPayments.Sum(p => p.Amount);
                
                result.Add(new RevenueByEventDto
                {
                    EventId = eventEntity.EventId,
                    EventName = eventEntity.EventName,
                    Revenue = revenue,
                    NetRevenue = revenue * 0.99m,
                    TicketsSold = ticketOrders.Where(t => eventPayments.Any(p => p.OrderId == t.OrderId)).Sum(t => t.Items.Sum(i => i.Quantity)),
                    EventDate = eventEntity.StartAt,
                    Status = GetEventStatus(eventEntity)
                });
            }
            
            return result.OrderByDescending(r => r.Revenue).ToList();
        }

        public async Task<string> GetUserIdAsync(string eventManagerId)
        {
            var user = await _context.Users.Find(u => u.AccountId == eventManagerId).FirstOrDefaultAsync();
            return user?.UserId.ToString() ?? string.Empty;
        }

        #endregion

        #region Helper Methods

        private BsonDocument GetGroupByExpression(GroupBy groupBy, string dateField)
        {
            return groupBy switch
            {
                GroupBy.Hour => new BsonDocument
                {
                    { "year", new BsonDocument("$year", dateField) },
                    { "month", new BsonDocument("$month", dateField) },
                    { "day", new BsonDocument("$dayOfMonth", dateField) },
                    { "hour", new BsonDocument("$hour", dateField) }
                },
                GroupBy.Day => new BsonDocument
                {
                    { "year", new BsonDocument("$year", dateField) },
                    { "month", new BsonDocument("$month", dateField) },
                    { "day", new BsonDocument("$dayOfMonth", dateField) }
                },
                GroupBy.Week => new BsonDocument
                {
                    { "year", new BsonDocument("$year", dateField) },
                    { "week", new BsonDocument("$week", dateField) }
                },
                GroupBy.Month => new BsonDocument
                {
                    { "year", new BsonDocument("$year", dateField) },
                    { "month", new BsonDocument("$month", dateField) }
                },
                GroupBy.Quarter => new BsonDocument
                {
                    { "year", new BsonDocument("$year", dateField) },
                    { "quarter", new BsonDocument("$ceil", new BsonDocument("$divide", new BsonArray { new BsonDocument("$month", dateField), 3 })) }
                },
                GroupBy.Year => new BsonDocument
                {
                    { "year", new BsonDocument("$year", dateField) }
                },
                _ => new BsonDocument("$dateToString", new BsonDocument
                {
                    { "format", "%Y-%m-%d" },
                    { "date", dateField }
                })
            };
        }

        private DateTime ParsePeriodFromBson(BsonValue bsonValue, GroupBy groupBy)
        {
            if (bsonValue.IsString)
            {
                return DateTime.Parse(bsonValue.AsString);
            }

            var doc = bsonValue.AsBsonDocument;
            var year = doc.GetValue("year", DateTime.Now.Year).ToInt32();
            var month = doc.GetValue("month", 1).ToInt32();
            var day = doc.GetValue("day", 1).ToInt32();
            var hour = doc.GetValue("hour", 0).ToInt32();

            return new DateTime(year, month, day, hour, 0, 0);
        }

        private string FormatPeriodLabel(DateTime period, GroupBy groupBy)
        {
            return groupBy switch
            {
                GroupBy.Hour => period.ToString("MMM dd, HH:00"),
                GroupBy.Day => period.ToString("MMM dd"),
                GroupBy.Week => $"Week {GetWeekOfYear(period)}, {period.Year}",
                GroupBy.Month => period.ToString("MMM yyyy"),
                GroupBy.Quarter => $"Q{(period.Month - 1) / 3 + 1} {period.Year}",
                GroupBy.Year => period.ToString("yyyy"),
                _ => period.ToString("MMM dd, yyyy")
            };
        }

        private int GetWeekOfYear(DateTime date)
        {
            var culture = System.Globalization.CultureInfo.CurrentCulture;
            return culture.Calendar.GetWeekOfYear(date, culture.DateTimeFormat.CalendarWeekRule, culture.DateTimeFormat.FirstDayOfWeek);
        }

        public async Task<string> GetEventManagerNameAsync(string eventManagerId)
        {
            var user = await _context.Users.Find(u => u.AccountId == eventManagerId).FirstOrDefaultAsync();
            return user?.FullName ?? "Unknown Event Manager";
        }

        public async Task<string> GetEventNameAsync(Guid eventId)
        {
            var eventEntity = await _context.Events.Find(e => e.EventId == eventId).FirstOrDefaultAsync();
            return eventEntity?.EventName ?? "Unknown Event";
        }

        #endregion

        #region Placeholder Implementations (để build thành công)

        public async Task<List<TopEventRevenueDto>> GetTopEventsByRevenueAsync(DateTime startDate, DateTime endDate, int limit = 10)
        {
            // Implementation placeholder
            return new List<TopEventRevenueDto>();
        }

        public async Task<UserGrowthDto> GetUserGrowthAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            // Implementation placeholder
            return new UserGrowthDto();
        }

        public async Task<UserDemographicsDto> GetUserDemographicsAsync(DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new UserDemographicsDto();
        }

        public async Task<UserActivityDto> GetUserActivityAsync(DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new UserActivityDto();
        }

        public async Task<EventOverviewDto> GetEventOverviewAsync(DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new EventOverviewDto();
        }

        public async Task<List<EventByStatusDto>> GetEventsByStatusAsync(DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new List<EventByStatusDto>();
        }

        public async Task<List<EventByCategoryDto>> GetEventsByCategoryAsync(DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new List<EventByCategoryDto>();
        }

        public async Task<List<EventPerformanceDto>> GetTopPerformingEventsAsync(DateTime startDate, DateTime endDate, int limit = 10)
        {
            // Implementation placeholder
            return new List<EventPerformanceDto>();
        }

        public async Task<EventApprovalMetricsDto> GetEventApprovalMetricsAsync(DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new EventApprovalMetricsDto();
        }

        public async Task<FinancialOverviewDto> GetFinancialOverviewAsync(DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new FinancialOverviewDto();
        }

        public async Task<WithdrawalStatisticsDto> GetWithdrawalStatisticsAsync(DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new WithdrawalStatisticsDto();
        }

        public async Task<PlatformFeeBreakdownDto> GetPlatformFeeBreakdownAsync(DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new PlatformFeeBreakdownDto();
        }

        public async Task<TicketStatisticsDto> GetEventManagerTicketStatsAsync(string eventManagerId, DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new TicketStatisticsDto();
        }

        public async Task<List<UpcomingEventDto>> GetEventManagerUpcomingEventsAsync(string eventManagerId)
        {
            // Implementation placeholder
            return new List<UpcomingEventDto>();
        }

        public async Task<List<EventManagerActivityDto>> GetEventManagerActivitiesAsync(string eventManagerId, DateTime startDate, DateTime endDate, int limit = 50)
        {
            // Implementation placeholder
            return new List<EventManagerActivityDto>();
        }

        public async Task<RevenueByEventDto> GetEventRevenueAsync(Guid eventId, DateTime startDate, DateTime endDate)
        {
            var eventEntity = await _context.Events.Find(e => e.EventId == eventId).FirstOrDefaultAsync();
            if (eventEntity == null)
                return new RevenueByEventDto();
                
            var ticketOrders = await _context.TicketOrders
                .Find(t => t.EventId == eventId.ToString())
                .ToListAsync();
                
            var eventOrderIds = ticketOrders.Select(t => t.OrderId).ToList();
            var eventPayments = await _context.Payments
                .Find(p => eventOrderIds.Contains(p.OrderId) && 
                          p.PaymentStatus == PaymentStatus.Success &&
                          p.PaidAt >= startDate && p.PaidAt <= endDate)
                .ToListAsync();
                
            var revenue = eventPayments.Sum(p => p.Amount);
            
            return new RevenueByEventDto
            {
                EventId = eventEntity.EventId,
                EventName = eventEntity.EventName,
                Revenue = revenue,
                NetRevenue = revenue * 0.99m,
                TicketsSold = ticketOrders.Where(t => eventPayments.Any(p => p.OrderId == t.OrderId)).Sum(t => t.Items.Sum(i => i.Quantity)),
                EventDate = eventEntity.StartAt,
                Status = GetEventStatus(eventEntity)
            };
        }

        public async Task<TicketStatisticsDto> GetEventTicketStatsAsync(Guid eventId, DateTime startDate, DateTime endDate)
        {
            // Implementation placeholder
            return new TicketStatisticsDto();
        }

        public async Task<List<EventManagerActivityDto>> GetEventActivitiesAsync(Guid eventId, DateTime startDate, DateTime endDate, int limit = 100)
        {
            // Implementation placeholder
            return new List<EventManagerActivityDto>();
        }

        public async Task<List<RecentActivityDto>> GetRecentSystemActivitiesAsync(int limit = 20)
        {
            // Implementation placeholder
            return new List<RecentActivityDto>();
        }

        public async Task<List<EventManagerActivityDto>> GetRecentEventManagerActivitiesAsync(string eventManagerId, int limit = 20)
        {
            // Implementation placeholder
            return new List<EventManagerActivityDto>();
        }

        public async Task<bool> IsEventManagerAuthorizedForEventAsync(string eventManagerId, Guid eventId)
        {
            // Check if they are the event owner
            var isOwner = await _context.Events
                .Find(e => e.EventId == eventId && e.CreatedBy == eventManagerId)
                .FirstOrDefaultAsync();
            
            if (isOwner != null) return true;
            
            // Check if they are assigned as co-manager for this specific event
            var isCoManager = await _context.EventManagers
                .Find(em => em.EventId == eventId.ToString() && em.AccountId == eventManagerId)
                .FirstOrDefaultAsync();
                
            return isCoManager != null;
        }

        private EventStatus GetEventStatus(Event eventEntity)
        {
            if (eventEntity.IsCancelled)
                return EventStatus.Cancelled;
                
            if (eventEntity.IsApproved == EventTime.Rejected)
                return EventStatus.Rejected;
                
            if (eventEntity.IsApproved == EventTime.Pending)
                return EventStatus.PendingApproval;
                
            if (eventEntity.IsApproved == EventTime.Approved)
            {
                var now = DateTime.UtcNow;
                if (eventEntity.EndAt < now)
                    return EventStatus.Completed;
                else if (eventEntity.StartAt <= now && eventEntity.EndAt > now)
                    return EventStatus.Active;
                else
                    return EventStatus.Approved;
            }
            
            return EventStatus.Draft;
        }

        public async Task<List<RevenueByPeriodDto>> GetRevenueAggregationAsync(DateTime startDate, DateTime endDate, GroupBy groupBy, List<Guid>? eventIds = null, List<string>? categoryIds = null, string? eventManagerId = null)
        {
            // Implementation placeholder
            return new List<RevenueByPeriodDto>();
        }

        public async Task<Dictionary<string, object>> GetCustomMetricsAsync(string metricType, DateTime startDate, DateTime endDate, Dictionary<string, object>? parameters = null)
        {
            // Implementation placeholder
            return new Dictionary<string, object>();
        }

        #endregion
    }
} 