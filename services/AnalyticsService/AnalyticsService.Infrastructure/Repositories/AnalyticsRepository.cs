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
            var totalUsers = Builders<User>.Filter.And(
                Builders<User>.Filter.Gte(u => u.CreatedAt, startDate),
                Builders<User>.Filter.Lte(u => u.CreatedAt, endDate));

            var accountIds = await _context.Users.Find(totalUsers).Project(u => u.AccountId).ToListAsync();
            var accountGuid = accountIds.Select(Guid.Parse).ToList();

            var totalActiveAccounts = await _context.Accounts.CountDocumentsAsync(
                Builders<Account>.Filter.And(
                    Builders<Account>.Filter.In(a => a.AccountId, accountGuid),
                    Builders<Account>.Filter.Eq(a => a.IsActive, true)
                ));

            var totalUsersCount = await _context.Users.CountDocumentsAsync(totalUsers);

            var totalEvents = await _context.Events.CountDocumentsAsync(Builders<Event>.Filter.And(
                Builders<Event>.Filter.Gte(e => e.CreatedAt, startDate),
                Builders<Event>.Filter.Lte(e => e.CreatedAt, endDate)));
            
            var activeEvents = await _context.Events.CountDocumentsAsync(Builders<Event>.Filter.And(
                Builders<Event>.Filter.Eq(e => e.IsActive, true),
                Builders<Event>.Filter.Eq(e => e.IsCancelled, false),
                Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Approved),
                Builders<Event>.Filter.Gte(e => e.ApprovedAt, startDate),
                Builders<Event>.Filter.Lte(e => e.ApprovedAt, endDate)));

            var completedEvents = await _context.Events.CountDocumentsAsync(Builders<Event>.Filter.And(
                Builders<Event>.Filter.Eq(e => e.IsCancelled, false),
                Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Approved),
                Builders<Event>.Filter.Lt(e => e.EndAt, endDate)));
            
            var pendingEventApprovals = await _context.Events.CountDocumentsAsync(
                Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Pending));
            
            var payments = await _context.Payments.Find(Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                Builders<Payment>.Filter.Lte(p => p.PaidAt, endDate),
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
            )).ToListAsync();
            var totalRevenue = payments.Sum(p => p.Amount);
            
            var orderIds = payments.Select(p => p.OrderId).ToList();
            var ticketOrders = await _context.TicketOrders.Find(Builders<TicketOrder>.Filter.In(o => o.OrderId, orderIds)).ToListAsync();
            var totalTickets = ticketOrders.Sum(t => t.Items.Sum(i => i.Quantity));
            
            var platformRevenue = totalRevenue * 0.01m;
            
            var pendingWithdrawals = await _context.FundTransactions.CountDocumentsAsync(Builders<FundTransaction>.Filter.And(
                Builders<FundTransaction>.Filter.Eq(ft => ft.TransactionType, TransactionType.Payout),
                Builders<FundTransaction>.Filter.Eq(ft => ft.TransactionStatus, TransactionStatus.Pending)
            ));

            var totalNews = await _context.News.CountDocumentsAsync(Builders<News>.Filter.And(
                Builders<News>.Filter.Gte(n => n.CreatedAt, startDate),
                Builders<News>.Filter.Lte(n => n.CreatedAt, endDate)));

            var totalTicketsOfAllEvent = await _context.Tickets.CountDocumentsAsync(Builders<Ticket>.Filter.And(
                Builders<Ticket>.Filter.Gte(t => t.CreatedAt, startDate),
                Builders<Ticket>.Filter.Lte(t => t.CreatedAt, endDate)));

            var pendingNewsApprovals = await _context.News.CountDocumentsAsync(
                Builders<News>.Filter.Eq(n => n.IsApprove, NewsStatus.Pending));

            var activeNews = await _context.News.CountDocumentsAsync(Builders<News>.Filter.And(
                Builders<News>.Filter.Eq(n => n.Status, true),
                Builders<News>.Filter.Gte(n => n.UpdatedAt, startDate),
                Builders<News>.Filter.Lte(n => n.UpdatedAt, endDate)));

            var pendingReportApprovals = await _context.Reports.CountDocumentsAsync(
                Builders<Report>.Filter.Eq(r => r.Status, Data.Mongo.Entities.ReportStatus.Pending));

            return new SystemOverviewDto
            {
                TotalUsers = (int)totalUsersCount,
                TotalEvents = (int)totalEvents,
                TotalTicketsSold = totalTickets,
                TotalRevenue = totalRevenue,
                PlatformRevenue = platformRevenue,
                PendingWithdrawals = (int)pendingWithdrawals,
                PendingEventApprovals = (int)pendingEventApprovals,
                ActiveEvents = (int)activeEvents,
                CompletedEvents = (int)completedEvents,
                PendingNewsApprovals = (int)pendingNewsApprovals,
                ActiveNews = (int)activeNews,
                ActiveUsers = (int)totalActiveAccounts,
                TotalNews = (int)totalNews,
                TotalTickets = (int)totalTicketsOfAllEvent,
                PendingReports = (int)pendingReportApprovals,

            };
        }

        public async Task<List<RevenueByPeriodDto>> GetRevenueTimelineAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var result = new List<RevenueByPeriodDto>();
            var current = startDate;
            
            while (current <= endDate)
            {
                DateTime periodEnd;
                string periodLabel;
                
                switch (groupBy)
                {
                    case GroupBy.Hour:
                        periodEnd = current.AddHours(1);
                        periodLabel = current.ToString("MMM dd, HH:00");
                        break;
                    case GroupBy.Day:
                        periodEnd = current.AddDays(1);
                        periodLabel = current.ToString("MMM dd");
                        break;
                    case GroupBy.Week:
                        periodEnd = current.AddDays(7);
                        periodLabel = $"Week {GetWeekOfYear(current)}, {current.Year}";
                        break;
                    case GroupBy.Month:
                        periodEnd = current.AddMonths(1);
                        periodLabel = current.ToString("MMM yyyy");
                        break;
                    case GroupBy.Year:
                        periodEnd = current.AddYears(1);
                        periodLabel = current.ToString("yyyy");
                        break;
                    default:
                        periodEnd = current.AddDays(1);
                        periodLabel = current.ToString("MMM dd");
                        break;
                }
                
                // Get payments for this period
                var periodPayments = await _context.Payments.Find(Builders<Payment>.Filter.And(
                    Builders<Payment>.Filter.Gte(p => p.PaidAt, current),
                    Builders<Payment>.Filter.Lt(p => p.PaidAt, periodEnd),
                    Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
                )).ToListAsync();
                
                var revenue = periodPayments.Sum(p => p.Amount);
                var platformFee = revenue * 0.01m;
                var transactionCount = periodPayments.Count;
                
                result.Add(new RevenueByPeriodDto
                {
                    Period = current,
                    Revenue = revenue,
                    PlatformFee = platformFee,
                    TransactionCount = transactionCount,
                    PeriodLabel = periodLabel
                });
                
                current = periodEnd;
            }
            
            return result;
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
            
            // Get all ticket orders for their events
            var ticketFilter = Builders<TicketOrder>.Filter.In(t => t.EventId, eventIds);
            var ticketOrders = await _context.TicketOrders.Find(ticketFilter).ToListAsync();
            
            // Get successful payments for these orders
            var orderIds = ticketOrders.Select(t => t.OrderId).ToList();
            var paymentFilter = Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.In(p => p.OrderId, orderIds),
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
            );
            var allPayments = await _context.Payments.Find(paymentFilter).ToListAsync();
            
            // Filter payments by date range for period-specific calculations
            var periodPayments = allPayments
                .Where(p => p.PaidAt >= startDate && p.PaidAt <= endDate)
                .ToList();
            
            var paidOrderIds = allPayments.Select(p => p.OrderId).ToList();
            
            // Calculate metrics
            var totalTicketsSold = ticketOrders
                .Where(t => paidOrderIds.Contains(t.OrderId))
                .Sum(t => t.Items.Sum(i => i.Quantity));
                
            var totalRevenue = allPayments.Sum(p => p.Amount);
            var availableBalance = totalRevenue * 0.99m; // After 1% platform fee
            
            // Get event counts with proper status checking
            var now = DateTime.UtcNow;
            var activeEvents = events.Count(e => 
                e.IsActive && 
                !e.IsCancelled && 
                e.IsApproved == EventTime.Approved &&
                e.StartAt <= now && 
                e.EndAt > now);
                
            var completedEvents = events.Count(e => 
                !e.IsCancelled && 
                e.IsApproved == EventTime.Approved &&
                e.EndAt < now);
            
            return new EventManagerOverviewDto
            {
                EventManagerId = Guid.Parse(eventManagerId),
                EventManagerName = await GetEventManagerNameAsync(eventManagerId),
                TotalEvents = events.Count,
                ActiveEvents = activeEvents,
                CompletedEvents = completedEvents,
                TotalTicketsSold = totalTicketsSold,
                TotalAttendees = totalTicketsSold, // Same as tickets sold for now
                TotalRevenue = totalRevenue,
                AvailableBalance = availableBalance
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
            var user = await _context.Users.Find(u => u.UserId.ToString() == eventManagerId).FirstOrDefaultAsync();
            return user?.FullName ?? "Unknown Event Manager";
        }

        public async Task<string> GetEventNameAsync(Guid eventId)
        {
            var eventEntity = await _context.Events.Find(e => e.EventId == eventId).FirstOrDefaultAsync();
            return eventEntity?.EventName ?? "Unknown Event";
        }

        #endregion

        #region Placeholder Implementations (để build thành công)

        public async Task<List<TopEventRevenueDto>> GetTopEventsByRevenueAsync(DateTime startDate, DateTime endDate, int limit = 3)
        {
            // Get all successful payments in the date range
            var paymentFilter = Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                Builders<Payment>.Filter.Lte(p => p.PaidAt, endDate),
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
            );
            
            var payments = await _context.Payments.Find(paymentFilter).ToListAsync();
            
            if (!payments.Any())
            return new List<TopEventRevenueDto>();

            // Get order IDs from payments
            var orderIds = payments.Select(p => p.OrderId).ToList();
            
            // Get ticket orders to find event IDs
            var orderFilter = Builders<TicketOrder>.Filter.In(o => o.OrderId, orderIds);
            var ticketOrders = await _context.TicketOrders.Find(orderFilter).ToListAsync();
            
            // Group by event and calculate revenue
            var eventRevenues = ticketOrders
                .Join(payments, order => order.OrderId, payment => payment.OrderId, (order, payment) => new { order.EventId, payment.Amount, order.Items })
                .GroupBy(x => x.EventId)
                .Select(g => new {
                    EventId = g.Key,
                    Revenue = g.Sum(x => x.Amount),
                    TicketsSold = g.Sum(x => x.Items.Sum(i => i.Quantity))
                })
                .OrderByDescending(x => x.Revenue)
                .Take(limit)
                .ToList();

            var result = new List<TopEventRevenueDto>();
            
            foreach (var eventRevenue in eventRevenues)
            {
                if (Guid.TryParse(eventRevenue.EventId, out var eventId))
                {
                    var eventEntity = await _context.Events.Find(e => e.EventId == eventId).FirstOrDefaultAsync();
                    if (eventEntity != null)
                    {
                        var eventManagerName = await GetEventManagerNameAsync(eventEntity.CreatedBy);
                        
                        result.Add(new TopEventRevenueDto
                        {
                            EventId = eventId,
                            EventName = eventEntity.EventName,
                            EventManagerName = eventManagerName,
                            Revenue = eventRevenue.Revenue,
                            TicketsSold = eventRevenue.TicketsSold,
                            EventDate = eventEntity.StartAt,
                            Status = GetEventStatus(eventEntity)
                        });
                    }
                }
            }
            
            return result;
        }

        public async Task<UserGrowthDto> GetUserGrowthAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var now = DateTime.UtcNow;

            var newUsers = await _context.Accounts.CountDocumentsAsync(Builders<Account>.Filter.And(
                Builders<Account>.Filter.Gte(u => u.CreatedAt, startDate),
                Builders<Account>.Filter.Lte(u => u.CreatedAt, endDate)));

            var newAccountFilterActive = await _context.Accounts.CountDocumentsAsync(Builders<Account>.Filter.And(
                Builders<Account>.Filter.Eq(a => a.IsActive, true),
                Builders<Account>.Filter.Gte(a => a.CreatedAt, startDate),
                Builders<Account>.Filter.Lte(a => a.CreatedAt, endDate)));
            var inactiveNewsUsers = (int)newUsers - (int)newAccountFilterActive;

            // Get user breakdown by role
            var accounts = await _context.Accounts.Find(Builders<Account>.Filter.Empty).ToListAsync();
            var usersByRole = accounts.GroupBy(a => a.Role.ToString()).ToDictionary(g => g.Key, g => g.Count());
            var onlineUsers = accounts.Count(a => a.IsOnline);

            // Get active vs inactive users
            var totalUsers = accounts.Count();
            var activeUsers = accounts.Count(a => a.IsActive);
            var inactiveUsers = (int)totalUsers - (int)activeUsers;

            // Generate growth chart data
            var growthChart = await GenerateUserGrowthChart(startDate, endDate, groupBy);

            return new UserGrowthDto
            {
                NewUsers = (int)newUsers,
                TotalUsers = (int)totalUsers,
                ActiveNewUsers = (int)newAccountFilterActive,
                GrowthChart = growthChart,
                InactiveNewUsers = inactiveNewsUsers,
                UsersByRole = usersByRole,
                OnlineUsers = onlineUsers,
                ActiveUsers = (int)activeUsers,
                InactiveUsers = inactiveUsers
            };
        }
        
        private async Task<List<UserGrowthByPeriodDto>> GenerateUserGrowthChart(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var result = new List<UserGrowthByPeriodDto>();
            var current = startDate;
            
            while (current <= endDate)
            {
                DateTime periodEnd;
                string periodLabel;
                
                switch (groupBy)
                {
                    case GroupBy.Hour:
                        periodEnd = current.AddHours(1);
                        periodLabel = current.ToString("MMM dd, HH:00");
                        break;
                    case GroupBy.Day:
                        periodEnd = current.AddDays(1);
                        periodLabel = current.ToString("MMM dd");
                        break;
                    case GroupBy.Week:
                        periodEnd = current.AddDays(7);
                        periodLabel = $"Week {GetWeekOfYear(current)}";
                        break;
                    case GroupBy.Month:
                        periodEnd = current.AddMonths(1);
                        periodLabel = current.ToString("MMM yyyy");
                        break;
                    case GroupBy.Year:
                        periodEnd = current.AddYears(1);
                        periodLabel = current.ToString("yyyy");
                        break;
                    default:
                        periodEnd = current.AddDays(1);
                        periodLabel = current.ToString("MMM dd");
                        break;
                }
                
                var newUsers = await _context.Accounts.CountDocumentsAsync(
                    Builders<Account>.Filter.And(
                        Builders<Account>.Filter.Gte(u => u.CreatedAt, current),
                        Builders<Account>.Filter.Lt(u => u.CreatedAt, periodEnd)
                    ));
                    
                var totalUsers = await _context.Accounts.CountDocumentsAsync(
                    Builders<Account>.Filter.Lt(u => u.CreatedAt, periodEnd));
                
                result.Add(new UserGrowthByPeriodDto
                {
                    Period = current,
                    NewUsers = (int)newUsers,
                    TotalUsers = (int)totalUsers,
                    PeriodLabel = periodLabel
                });
                
                current = periodEnd;
            }
            
            return result;
        }

        public async Task<UserDemographicsDto> GetUserDemographicsAsync(DateTime startDate, DateTime endDate)
        {
            var users = await _context.Users.Find(Builders<User>.Filter.Empty).ToListAsync();
            
            // Group by gender
            var usersByGender = users.GroupBy(u => u.Gender.ToString()).ToDictionary(g => g.Key, g => g.Count());
            
            // Group by location (only users with location data)
            var usersByLocation = users
                .Where(u => !string.IsNullOrEmpty(u.Location))
                .GroupBy(u => u.Location!)
                .ToDictionary(g => g.Key, g => g.Count());
            
            // Group by age groups
            var usersByAgeGroup = new Dictionary<string, int>();
            var currentYear = DateTime.Now.Year;
            
            foreach (var user in users.Where(u => u.Dob.HasValue))
            {
                var age = currentYear - user.Dob!.Value.Year;
                var ageGroup = age switch
                {
                    < 18 => "Under 18",
                    >= 18 and < 25 => "18-24",
                    >= 25 and < 35 => "25-34",
                    >= 35 and < 45 => "35-44",
                    >= 45 and < 55 => "45-54",
                    >= 55 and < 65 => "55-64",
                    _ => "65+"
                };
                
                if (usersByAgeGroup.ContainsKey(ageGroup))
                    usersByAgeGroup[ageGroup]++;
                else
                    usersByAgeGroup[ageGroup] = 1;
            }
            
            // Calculate average age
            var usersWithAge = users.Where(u => u.Dob.HasValue).ToList();
            var averageAge = usersWithAge.Any() 
                ? usersWithAge.Average(u => currentYear - u.Dob!.Value.Year) 
                : 0;

            return new UserDemographicsDto
            {
                UsersByGender = usersByGender,
                UsersByLocation = usersByLocation,
                UsersByAgeGroup = usersByAgeGroup,
                AverageAge = averageAge
            };
        }

        public async Task<UserActivityDto> GetUserActivityAsync(DateTime startDate, DateTime endDate)
        {
            var now = DateTime.UtcNow;
            var today = now.Date;
            var weekAgo = today.AddDays(-7);
            var monthAgo = today.AddDays(-30);

            // Daily active users (users who logged in today)
            var dailyActiveUsers = await _context.Accounts.CountDocumentsAsync(
                Builders<Account>.Filter.Gte(a => a.LastActiveAt, today));

            // Weekly active users (users who logged in in the last 7 days)
            var weeklyActiveUsers = await _context.Accounts.CountDocumentsAsync(
                Builders<Account>.Filter.Gte(a => a.LastActiveAt, weekAgo));

            // Monthly active users (users who logged in in the last 30 days)
            var monthlyActiveUsers = await _context.Accounts.CountDocumentsAsync(
                Builders<Account>.Filter.Gte(a => a.LastActiveAt, monthAgo));

            // Generate activity trend
            var activityTrend = await GenerateUserActivityTrend(startDate, endDate);

            return new UserActivityDto
            {
                DailyActiveUsers = (int)dailyActiveUsers,
                WeeklyActiveUsers = (int)weeklyActiveUsers,
                MonthlyActiveUsers = (int)monthlyActiveUsers,
                ActivityTrend = activityTrend
            };
        }
        
        private async Task<List<UserActivityByPeriodDto>> GenerateUserActivityTrend(DateTime startDate, DateTime endDate)
        {
            var result = new List<UserActivityByPeriodDto>();
            var current = startDate;
            
            while (current <= endDate)
            {
                var nextDay = current.AddDays(1);
                
                // Count users who were active on this day
                var activeUsers = await _context.Accounts.CountDocumentsAsync(
                    Builders<Account>.Filter.And(
                        Builders<Account>.Filter.Gte(a => a.LastActiveAt, current),
                        Builders<Account>.Filter.Lt(a => a.LastActiveAt, nextDay)
                    ));
                
                // Count new users who joined on this day
                var newUsers = await _context.Users.CountDocumentsAsync(
                    Builders<User>.Filter.And(
                        Builders<User>.Filter.Gte(u => u.CreatedAt, current),
                        Builders<User>.Filter.Lt(u => u.CreatedAt, nextDay)
                    ));
                
                result.Add(new UserActivityByPeriodDto
                {
                    Period = current,
                    ActiveUsers = (int)activeUsers,
                    NewUsers = (int)newUsers,
                    PeriodLabel = current.ToString("MMM dd")
                });
                
                current = nextDay;
            }
            
            return result;
        }

        public async Task<EventOverviewDto> GetEventOverviewAsync(DateTime startDate, DateTime endDate)
        {
            var now = DateTime.UtcNow;

            var events = await _context.Events.Find(Builders<Event>.Filter.Empty).ToListAsync();

            var totalEvents = events.Count();
            var eventsActive = events.Count(e => e.IsActive && !e.IsCancelled && e.IsApproved == EventTime.Approved);
            var eventsFilter = events.Count(e => e.CreatedAt >= startDate && e.CreatedAt <= endDate);
            var eventsActiveFilter = events.Count(e =>
                e.IsActive &&
                !e.IsCancelled &&
                e.IsApproved == EventTime.Approved &&
                e.CreatedAt >= startDate &&
                e.CreatedAt <= endDate);

            var upcomingEvents = events.Count(e => 
                e.IsApproved == EventTime.Approved && 
                e.IsActive && 
                !e.IsCancelled && 
                e.StartAt > now);
            
            var ongoingEvents = events.Count(e =>
                e.IsApproved == EventTime.Approved &&
                e.IsActive &&
                !e.IsCancelled &&
                e.StartAt <= now &&
                e.EndAt > now);

            var completedEvents = events.Count(e =>
                e.IsApproved == EventTime.Approved &&
                !e.IsCancelled &&
                e.EndAt < now);

            var pendingEventApprovals = events.Count(e =>
                e.IsApproved == EventTime.Pending);

            var rejectedEvents = events.Count(e =>
                e.IsApproved == EventTime.Rejected && e.IsCancelled == false);

            var cancelledEvents = events.Count(e =>
                e.IsCancelled);

            // Calculate average ticket price
            var tickets = await _context.Tickets.Find(Builders<Ticket>.Filter.Empty).ToListAsync();
            var averageTicketPrice = tickets.Any() ? tickets.Average(t => t.TicketPrice) : 0;
            
            // Calculate average event duration
            //var events = await _context.Events.Find(Builders<Event>.Filter.Empty).ToListAsync();
            var averageEventDuration = events.Any() 
                ? events.Average(e => (e.EndAt - e.StartAt).TotalHours) 
                : 0;

            return new EventOverviewDto
            {
                TotalEvents = (int)totalEvents,
                TotalActiveEvents = (int)eventsActive,
                TotalActiveEventsFilter = (int)eventsActiveFilter,
                TotalEventsFilter = (int)eventsFilter,
                UpcomingEvents = (int)upcomingEvents,
                OngoingEvents = (int)ongoingEvents,
                PendingEvents = (int)pendingEventApprovals,
                RejectedEvents = (int)rejectedEvents,
                CancelledEvents = (int)cancelledEvents,
                CompletedEvents = (int)completedEvents,
                AverageTicketPrice = averageTicketPrice,
                AverageEventDuration = averageEventDuration
            };
        }

        public async Task<List<EventByStatusDto>> GetEventsByStatusAsync(DateTime startDate, DateTime endDate)
        {
            var events = await _context.Events.Find(Builders<Event>.Filter.Empty).ToListAsync();
            var totalEvents = events.Count;
            
            var statusCounts = new Dictionary<EventStatus, int>();
            
            foreach (var eventEntity in events)
            {
                var status = GetEventStatus(eventEntity);
                if (statusCounts.ContainsKey(status))
                    statusCounts[status]++;
                else
                    statusCounts[status] = 1;
            }
            
            var result = new List<EventByStatusDto>();
            
            foreach (var statusCount in statusCounts)
            {
                var percentage = totalEvents > 0 ? (decimal)statusCount.Value / totalEvents * 100 : 0;
                result.Add(new EventByStatusDto
                {
                    Status = statusCount.Key,
                    Count = statusCount.Value,
                    Percentage = Math.Round(percentage, 2)
                });
            }
            
            return result.OrderByDescending(x => x.Count).ToList();
        }

        public async Task<List<EventByCategoryDto>> GetEventsByCategoryAsync(DateTime startDate, DateTime endDate)
        {
            var events = await _context.Events.Find(Builders<Event>.Filter.Empty).ToListAsync();
            var categories = await _context.Categories.Find(Builders<Category>.Filter.Empty).ToListAsync();
            
            var result = new List<EventByCategoryDto>();
            
            foreach (var category in categories)
            {
                var categoryEvents = events.Where(e => e.CategoryIds.Contains(category.CategoryId.ToString())).ToList();
                
                if (categoryEvents.Any())
                {
                    // Calculate revenue for this category
                    var eventIds = categoryEvents.Select(e => e.EventId.ToString()).ToList();
                    var categoryRevenue = await CalculateRevenueForEvents(eventIds, startDate, endDate);
                    var ticketsSold = await CalculateTicketsSoldForEvents(eventIds, startDate, endDate);
                    
                    result.Add(new EventByCategoryDto
                    {
                        CategoryId = category.CategoryId.ToString(),
                        CategoryName = category.CategoryName,
                        Count = categoryEvents.Count,
                        Revenue = categoryRevenue,
                        TicketsSold = ticketsSold
                    });
                }
            }
            
            return result.OrderByDescending(x => x.Revenue).ToList();
        }
        
        private async Task<decimal> CalculateRevenueForEvents(List<string> eventIds, DateTime startDate, DateTime endDate)
        {
            var orders = await _context.TicketOrders
                .Find(Builders<TicketOrder>.Filter.In(o => o.EventId, eventIds))
                .ToListAsync();
                
            var orderIds = orders.Select(o => o.OrderId).ToList();
            
            var payments = await _context.Payments
                .Find(Builders<Payment>.Filter.And(
                    Builders<Payment>.Filter.In(p => p.OrderId, orderIds),
                    Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success),
                    Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                    Builders<Payment>.Filter.Lte(p => p.PaidAt, endDate)
                ))
                .ToListAsync();
                
            return payments.Sum(p => p.Amount);
        }
        
        private async Task<int> CalculateTicketsSoldForEvents(List<string> eventIds, DateTime startDate, DateTime endDate)
        {
            var orders = await _context.TicketOrders
                .Find(Builders<TicketOrder>.Filter.In(o => o.EventId, eventIds))
                .ToListAsync();
                
            var orderIds = orders.Select(o => o.OrderId).ToList();
            
            var payments = await _context.Payments
                .Find(Builders<Payment>.Filter.And(
                    Builders<Payment>.Filter.In(p => p.OrderId, orderIds),
                    Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success),
                    Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                    Builders<Payment>.Filter.Lte(p => p.PaidAt, endDate)
                ))
                .ToListAsync();
                
            var successfulOrderIds = payments.Select(p => p.OrderId).ToList();
            var successfulOrders = orders.Where(o => successfulOrderIds.Contains(o.OrderId)).ToList();
            
            return successfulOrders.Sum(o => o.Items.Sum(i => i.Quantity));
        }

        public async Task<List<EventPerformanceDto>> GetTopPerformingEventsAsync(DateTime startDate, DateTime endDate, int limit = 3)
        {
            var events = await _context.Events.Find(Builders<Event>.Filter.Empty).ToListAsync();
            var result = new List<EventPerformanceDto>();
            
            foreach (var eventEntity in events)
            {
                var eventRevenue = await CalculateRevenueForEvents(new List<string> { eventEntity.EventId.ToString() }, startDate, endDate);
                var ticketsSold = await CalculateTicketsSoldForEvents(new List<string> { eventEntity.EventId.ToString() }, startDate, endDate);
                
                // Get total tickets for this event
                var tickets = await _context.Tickets
                    .Find(Builders<Ticket>.Filter.Eq(t => t.EventId, eventEntity.EventId.ToString()))
                    .ToListAsync();
                var totalTickets = tickets.Sum(t => t.QuantityAvailable);
                
                var soldPercentage = totalTickets > 0 ? (decimal)ticketsSold / totalTickets * 100 : 0;
                var eventManagerName = await GetEventManagerNameAsync(eventEntity.CreatedBy);
                
                result.Add(new EventPerformanceDto
                {
                    EventId = eventEntity.EventId,
                    EventName = eventEntity.EventName,
                    EventManagerName = eventManagerName,
                    Revenue = eventRevenue,
                    TicketsSold = ticketsSold,
                    TotalTickets = totalTickets,
                    SoldPercentage = Math.Round(soldPercentage, 2),
                    EventDate = eventEntity.StartAt,
                    Status = GetEventStatus(eventEntity)
                });
            }
            
            return result.OrderByDescending(x => x.Revenue).Take(limit).ToList();
        }

        public async Task<EventApprovalMetricsDto> GetEventApprovalMetricsAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var now = DateTime.UtcNow;
            var minTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var events = await _context.Events
                .Find(e => e.CreatedAt >= startDate && e.CreatedAt <= endDate)
                .ToListAsync();

            var totalEvents = events.Count;
            var pendingApprovals = events.Count(e => e.IsApproved == EventTime.Pending);

            var approvedEvents = events.Count(e => e.IsApproved == EventTime.Approved);
            var rejectedEvents = events.Count(e => e.IsApproved == EventTime.Rejected && e.IsCancelled == false);
            var cancelledEvents = events.Count(e => e.IsCancelled);

            var averageApprovalTimeHours = events.Count > 0
                ? events.Where(e => e.IsApproved == EventTime.Approved && e.ApprovedAt.HasValue)
                .Average(e => (e.ApprovedAt.Value - e.CreatedAt).TotalHours) : 0;

            // Generate approval trend
            var approvalTrend = await GenerateEventApprovalTrend(startDate, endDate, groupBy);

            return new EventApprovalMetricsDto
            {
                TotalEvents = (int)totalEvents,
                PendingApprovals = (int)pendingApprovals,
                ApprovedEvents = (int)approvedEvents,
                RejectedEvents = (int)rejectedEvents,
                CancelledEvents = (int)cancelledEvents,
                AverageApprovalTimeHours = averageApprovalTimeHours,
                ApprovalTrend = approvalTrend
            };
        }
        
        private async Task<List<EventApprovalTrendDto>> GenerateEventApprovalTrend(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var result = new List<EventApprovalTrendDto>();
            var current = startDate;
            
            while (current <= endDate)
            {
                DateTime periodEnd;
                string periodLabel;
                
                switch (groupBy)
                {
                    case GroupBy.Hour:
                        periodEnd = current.AddHours(1);
                        periodLabel = current.ToString("MMM dd, HH:00");
                        break;
                    case GroupBy.Day:
                        periodEnd = current.AddDays(1);
                        periodLabel = current.ToString("MMM dd");
                        break;
                    case GroupBy.Week:
                        periodEnd = current.AddDays(7);
                        periodLabel = $"Week {GetWeekOfYear(current)}, {current.Year}";
                        break;
                    case GroupBy.Month:
                        periodEnd = current.AddMonths(1);
                        periodLabel = current.ToString("MMM yyyy");
                        break;
                    case GroupBy.Year:
                        periodEnd = current.AddYears(1);
                        periodLabel = current.ToString("yyyy");
                        break;
                    default:
                        periodEnd = current.AddDays(1);
                        periodLabel = current.ToString("MMM dd");
                        break;
                }
                
                // Count approved events in this period
                var approved = await _context.Events.CountDocumentsAsync(
                    Builders<Event>.Filter.And(
                        Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Approved),
                        Builders<Event>.Filter.Gte(e => e.ApprovedAt, current),
                        Builders<Event>.Filter.Lt(e => e.ApprovedAt, periodEnd)
                    ));
                
                // Count rejected events in this period
                var rejected = await _context.Events.CountDocumentsAsync(
                    Builders<Event>.Filter.And(
                        Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Rejected),
                        Builders<Event>.Filter.Eq(e => e.IsCancelled, false),
                        Builders<Event>.Filter.Gte(e => e.ApprovedAt, current),
                        Builders<Event>.Filter.Lt(e => e.ApprovedAt, periodEnd)
                    ));
                
                // Count pending events created in this period
                var pending = await _context.Events.CountDocumentsAsync(
                    Builders<Event>.Filter.And(
                        Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Pending),
                        Builders<Event>.Filter.Gte(e => e.CreatedAt, current),
                        Builders<Event>.Filter.Lt(e => e.CreatedAt, periodEnd)
                    ));
                
                result.Add(new EventApprovalTrendDto
                {
                    Period = current,
                    Approved = (int)approved,
                    Rejected = (int)rejected,
                    Pending = (int)pending,
                    PeriodLabel = periodLabel
                });
                
                current = periodEnd;
            }
            
            return result;
        }

        public async Task<FinancialOverviewDto> GetFinancialOverviewAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var now = DateTime.UtcNow;
            var minTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            //var today = now.Date;
            //var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
            //var startOfMonth = new DateTime(today.Year, today.Month, 1);
            //var startOfYear = new DateTime(today.Year, 1, 1);

            // Get today's revenue
            //var todayRevenue = await GetRevenueForPeriod(today, today.AddDays(1));

            //// Get week revenue
            //var weekRevenue = await GetRevenueForPeriod(startOfWeek, now);

            //// Get month revenue
            //var monthRevenue = await GetRevenueForPeriod(startOfMonth, now);

            //// Get year revenue
            //var yearRevenue = await GetRevenueForPeriod(startOfYear, now);
            var revenueFilter = await GetRevenueForPeriod(startDate, endDate);
            var totalRevenue = await GetRevenueForPeriod(minTime, now);

            // Get revenue timeline for the specified period
            var revenueTimeline = await GetRevenueTimelineAsync(startDate, endDate, groupBy);
            
            // Get top events by revenue
            var topEventsByRevenue = await GetTopEventsByRevenueAsync(startDate, endDate, 5);
            
            // Get withdrawal statistics
            var withdrawalStats = await GetWithdrawalStatisticsAsync(startDate, endDate);
            
            // Get platform fee breakdown
            var platformFees = await GetPlatformFeeBreakdownAsync(startDate, endDate);

            return new FinancialOverviewDto
            {
                TotalRevenue = totalRevenue,
                RevenueFilter = revenueFilter,
                RevenueTimeline = revenueTimeline,
                TopEventsByRevenue = topEventsByRevenue,
                WithdrawalStats = withdrawalStats,
                PlatformFees = platformFees
            };
        }
        
        private async Task<decimal> GetRevenueForPeriod(DateTime startDate, DateTime endDate)
        {
            var paymentFilter = Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                Builders<Payment>.Filter.Lt(p => p.PaidAt, endDate),
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
            );
            
            var payments = await _context.Payments.Find(paymentFilter).ToListAsync();
            return payments.Sum(p => p.Amount);
        }

        public async Task<WithdrawalStatisticsDto> GetWithdrawalStatisticsAsync(DateTime startDate, DateTime endDate)
        {
            var withdrawalFilter = Builders<FundTransaction>.Filter.And(
                Builders<FundTransaction>.Filter.Eq(ft => ft.TransactionType, TransactionType.Payout),
                Builders<FundTransaction>.Filter.Gte(ft => ft.CreatedAt, startDate),
                Builders<FundTransaction>.Filter.Lte(ft => ft.CreatedAt, endDate)
            );
            
            var withdrawals = await _context.FundTransactions.Find(withdrawalFilter).ToListAsync();
            
            var totalRequests = withdrawals.Count;
            var pendingRequests = withdrawals.Count(w => w.TransactionStatus == TransactionStatus.Pending);
            var approvedRequests = withdrawals.Count(w => w.TransactionStatus == TransactionStatus.Paid);
            var rejectedRequests = withdrawals.Count(w => w.TransactionStatus == TransactionStatus.Failed || w.TransactionStatus == TransactionStatus.Rejected);
            
            var approvedWithdrawals = withdrawals.Where(w => w.TransactionStatus == TransactionStatus.Paid).ToList();
            var totalWithdrawn = approvedWithdrawals.Sum(w => w.Amount);
            var pendingAmount = withdrawals.Where(w => w.TransactionStatus == TransactionStatus.Pending).Sum(w => w.Amount);
            var averageWithdrawalAmount = approvedWithdrawals.Any() ? approvedWithdrawals.Average(w => w.Amount) : 0;
            
            // Calculate average processing time for approved withdrawals
            var averageProcessingTimeHours = 0.0;
            var completedWithProcessingTime = approvedWithdrawals.Where(w => w.ProcessedBy.HasValue).ToList();
            if (completedWithProcessingTime.Any())
            {
                // We don't have processed timestamp, so we'll estimate based on created vs now
                // This is a simplified calculation - in real system you'd track processing timestamps
                averageProcessingTimeHours = 24.0; // Placeholder average
            }

            return new WithdrawalStatisticsDto
            {
                TotalRequests = totalRequests,
                PendingRequests = pendingRequests,
                ApprovedRequests = approvedRequests,
                RejectedRequests = rejectedRequests,
                TotalWithdrawn = totalWithdrawn,
                PendingAmount = pendingAmount,
                AverageWithdrawalAmount = averageWithdrawalAmount,
                AverageProcessingTimeHours = averageProcessingTimeHours
            };
        }

        public async Task<PlatformFeeBreakdownDto> GetPlatformFeeBreakdownAsync(DateTime startDate, DateTime endDate)
        {
            var now = DateTime.UtcNow;
            //var startOfMonth = new DateTime(now.Year, now.Month, 1);
            //var startOfYear = new DateTime(now.Year, 1, 1);

            // Get all successful payments for platform fee calculation
            var allPaymentsFilter = Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success);
            var allPayments = await _context.Payments.Find(allPaymentsFilter).ToListAsync();
            
            // Calculate total platform fee collected (1% of all revenue)
            var totalCollected = allPayments.Sum(p => p.Amount) * 0.01m;
            
            //// Calculate this month's platform fee
            //var thisMonthPayments = allPayments.Where(p => p.PaidAt >= startOfMonth && p.PaidAt <= now).ToList();
            //var thisMonth = thisMonthPayments.Sum(p => p.Amount) * 0.01m;
            
            //// Calculate this year's platform fee
            //var thisYearPayments = allPayments.Where(p => p.PaidAt >= startOfYear && p.PaidAt <= now).ToList();
            //var thisYear = thisYearPayments.Sum(p => p.Amount) * 0.01m;
            var totalCollectedFilter = Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                Builders<Payment>.Filter.Lte(p => p.PaidAt, endDate),
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
            );
            var totalCollectedPaymentsFilter = await _context.Payments.Find(totalCollectedFilter).ToListAsync();
            var totalFiltered = totalCollectedPaymentsFilter.Sum(p => p.Amount) * 0.01m;

            // Calculate average per event
            var eventIds = allPayments.SelectMany(p => {
                // Get order for this payment to find event ID
                var order = _context.TicketOrders.Find(o => o.OrderId == p.OrderId).FirstOrDefault();
                return order != null ? new[] { order.EventId } : new string[0];
            }).Distinct().ToList();
            
            var averagePerEvent = eventIds.Any() ? totalCollected / eventIds.Count : 0;
            var avenragePerEventFilter = eventIds.Any() ? totalFiltered / eventIds.Count : 0;

            // Get top contributing events in the specified period
            var periodPaymentsFilter = Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                Builders<Payment>.Filter.Lte(p => p.PaidAt, endDate),
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success)
            );
            
            var periodPayments = await _context.Payments.Find(periodPaymentsFilter).ToListAsync();
            var orderIds = periodPayments.Select(p => p.OrderId).ToList();
            var orders = await _context.TicketOrders.Find(Builders<TicketOrder>.Filter.In(o => o.OrderId, orderIds)).ToListAsync();
            
            var topContributingEvents = new List<PlatformFeeByEventDto>();
            
            var eventContributions = orders
                .Join(periodPayments, order => order.OrderId, payment => payment.OrderId, (order, payment) => new { order.EventId, payment.Amount })
                .GroupBy(x => x.EventId)
                .Select(g => new {
                    EventId = g.Key,
                    EventRevenue = g.Sum(x => x.Amount),
                    FeeCollected = g.Sum(x => x.Amount) * 0.01m
                })
                .OrderByDescending(x => x.FeeCollected)
                .Take(5)
                .ToList();

            foreach (var contribution in eventContributions)
            {
                if (Guid.TryParse(contribution.EventId, out var eventId))
                {
                    var eventEntity = await _context.Events.Find(e => e.EventId == eventId).FirstOrDefaultAsync();
                    if (eventEntity != null)
                    {
                        topContributingEvents.Add(new PlatformFeeByEventDto
                        {
                            EventId = eventId,
                            EventName = eventEntity.EventName,
                            FeeCollected = contribution.FeeCollected,
                            EventRevenue = contribution.EventRevenue
                        });
                    }
                }
            }

            return new PlatformFeeBreakdownDto
            {
                TotalCollected = totalCollected,
                TotalCollectFilter = totalFiltered,
                AveragePerEventFilter = avenragePerEventFilter,
                AveragePerEvent = averagePerEvent,
                TopContributingEvents = topContributingEvents
            };
        }

        public async Task<TicketStatisticsDto> GetEventManagerTicketStatsAsync(string eventManagerId, DateTime startDate, DateTime endDate)
        {
            // Get all events for this event manager
            var events = await _context.Events
                .Find(e => e.CreatedBy == eventManagerId)
                .ToListAsync();
                
            var eventIds = events.Select(e => e.EventId.ToString()).ToList();
            
            // Get all tickets for their events
            var tickets = await _context.Tickets
                .Find(Builders<Ticket>.Filter.In(t => t.EventId, eventIds))
                .ToListAsync();
                
            var totalTicketsCreated = tickets.Sum(t => t.QuantityAvailable);
            var totalTicketsSold = await CalculateTicketsSoldForEvents(eventIds, startDate, endDate);
            
            var overallSoldPercentage = totalTicketsCreated > 0 
                ? (decimal)totalTicketsSold / totalTicketsCreated * 100 
                : 0;
                
            var averageTicketPrice = tickets.Any() ? tickets.Average(t => t.TicketPrice) : 0;
            
            // Generate sales trend
            var salesTrend = await GenerateTicketSalesTrend(eventIds, startDate, endDate);

            return new TicketStatisticsDto
            {
                TotalTicketsCreated = totalTicketsCreated,
                TotalTicketsSold = totalTicketsSold,
                OverallSoldPercentage = Math.Round(overallSoldPercentage, 2),
                AverageTicketPrice = averageTicketPrice,
                SalesTrend = salesTrend
            };
        }
        
        private async Task<List<TicketSalesTrendDto>> GenerateTicketSalesTrend(List<string> eventIds, DateTime startDate, DateTime endDate)
        {
            var result = new List<TicketSalesTrendDto>();
            var current = startDate;
            
            while (current <= endDate)
            {
                var nextDay = current.AddDays(1);
                
                var dayTicketsSold = await CalculateTicketsSoldForEvents(eventIds, current, nextDay);
                var dayRevenue = await CalculateRevenueForEvents(eventIds, current, nextDay);
                
                result.Add(new TicketSalesTrendDto
                {
                    Period = current,
                    TicketsSold = dayTicketsSold,
                    Revenue = dayRevenue,
                    PeriodLabel = current.ToString("MMM dd")
                });
                
                current = nextDay;
            }
            
            return result;
        }

        public async Task<List<UpcomingEventDto>> GetEventManagerUpcomingEventsAsync(string eventManagerId)
        {
            var now = DateTime.UtcNow;
            
            // Get upcoming events for this event manager
            var upcomingEvents = await _context.Events
                .Find(Builders<Event>.Filter.And(
                    Builders<Event>.Filter.Eq(e => e.CreatedBy, eventManagerId),
                    Builders<Event>.Filter.Eq(e => e.IsActive, true),
                    Builders<Event>.Filter.Eq(e => e.IsCancelled, false),
                    Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Approved),
                    Builders<Event>.Filter.Gt(e => e.StartAt, now)
                ))
                .ToListAsync();
                
            var result = new List<UpcomingEventDto>();
            
            foreach (var eventEntity in upcomingEvents)
            {
                // Get tickets for this event
                var tickets = await _context.Tickets
                    .Find(Builders<Ticket>.Filter.Eq(t => t.EventId, eventEntity.EventId.ToString()))
                    .ToListAsync();
                var totalTickets = tickets.Sum(t => t.QuantityAvailable);
                
                // Get sold tickets
                var ticketsSold = await CalculateTicketsSoldForEvents(
                    new List<string> { eventEntity.EventId.ToString() }, 
                    DateTime.MinValue, 
                    now);
                
                // Get revenue
                var revenue = await CalculateRevenueForEvents(
                    new List<string> { eventEntity.EventId.ToString() },
                    DateTime.MinValue,
                    now);
                
                var daysUntilEvent = (int)(eventEntity.StartAt.Date - now.Date).TotalDays;
                
                result.Add(new UpcomingEventDto
                {
                    EventId = eventEntity.EventId,
                    EventName = eventEntity.EventName,
                    EventDate = eventEntity.StartAt,
                    Status = GetEventStatus(eventEntity),
                    TotalTickets = totalTickets,
                    TicketsSold = ticketsSold,
                    Revenue = revenue,
                    DaysUntilEvent = daysUntilEvent
                });
            }
            
            return result.OrderBy(x => x.EventDate).ToList();
        }

        public async Task<List<EventManagerActivityDto>> GetEventManagerActivitiesAsync(string eventManagerId, DateTime startDate, DateTime endDate, int limit = 20)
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

        public async Task<List<EventManagerActivityDto>> GetEventActivitiesAsync(Guid eventId, DateTime startDate, DateTime endDate, int limit = 20)
        {
            // Implementation placeholder
            return new List<EventManagerActivityDto>();
        }

        public async Task<List<RecentActivityDto>> GetRecentSystemActivitiesAsync(int limit = 5)
        {
            var result = new List<RecentActivityDto>();
            var now = DateTime.UtcNow;
            var recentThreshold = now.AddDays(-7); // Get activities from last 7 days
            
            // Get recent user registrations
            var recentUsers = await _context.Users
                .Find(Builders<User>.Filter.Gte(u => u.CreatedAt, recentThreshold))
                .SortByDescending(u => u.CreatedAt)
                .Limit(limit / 4)
                .ToListAsync();
                
            foreach (var user in recentUsers)
            {
                result.Add(new RecentActivityDto
                {
                    ActivityType = "USER_REGISTERED",
                    Description = $"New user registered: {user.FullName}",
                    UserName = user.FullName,
                    Timestamp = user.CreatedAt,
                    RelatedEntityId = user.UserId.ToString(),
                    RelatedEntityType = "User"
                });
            }
            
            // Get recent event creations
            var recentEvents = await _context.Events
                .Find(Builders<Event>.Filter.Gte(e => e.CreatedAt, recentThreshold))
                .SortByDescending(e => e.CreatedAt)
                .Limit(limit / 4)
                .ToListAsync();
                
            foreach (var eventEntity in recentEvents)
            {
                var eventManagerName = await GetEventManagerNameAsync(eventEntity.CreatedBy);
                result.Add(new RecentActivityDto
                {
                    ActivityType = "EVENT_CREATED",
                    Description = $"New event created: {eventEntity.EventName}",
                    UserName = eventManagerName,
                    Timestamp = eventEntity.CreatedAt,
                    RelatedEntityId = eventEntity.EventId.ToString(),
                    RelatedEntityType = "Event"
                });
            }
            
            // Get recent event approvals
            var recentApprovals = await _context.Events
                .Find(Builders<Event>.Filter.And(
                    Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Approved),
                    Builders<Event>.Filter.Gte(e => e.ApprovedAt, recentThreshold)
                ))
                .SortByDescending(e => e.ApprovedAt)
                .Limit(limit / 4)
                .ToListAsync();
                
            foreach (var eventEntity in recentApprovals)
            {
                var adminName = eventEntity.ApprovedBy ?? "System Admin";
                result.Add(new RecentActivityDto
                {
                    ActivityType = "EVENT_APPROVED",
                    Description = $"Event approved: {eventEntity.EventName}",
                    UserName = adminName,
                    Timestamp = eventEntity.ApprovedAt ?? eventEntity.CreatedAt,
                    RelatedEntityId = eventEntity.EventId.ToString(),
                    RelatedEntityType = "Event"
                });
            }
            
            // Get recent withdrawal requests
            var recentWithdrawals = await _context.FundTransactions
                .Find(Builders<FundTransaction>.Filter.And(
                    Builders<FundTransaction>.Filter.Eq(ft => ft.TransactionType, TransactionType.Payout),
                    Builders<FundTransaction>.Filter.Gte(ft => ft.CreatedAt, recentThreshold)
                ))
                .SortByDescending(ft => ft.CreatedAt)
                .Limit(limit / 4)
                .ToListAsync();
                
            foreach (var withdrawal in recentWithdrawals)
            {
                var eventManagerName = await GetEventManagerNameAsync(withdrawal.InitiatedBy.ToString());
                var status = withdrawal.TransactionStatus.ToString().ToLower();
                result.Add(new RecentActivityDto
                {
                    ActivityType = "WITHDRAWAL_REQUESTED",
                    Description = $"Withdrawal {status}: {withdrawal.Amount:C}",
                    UserName = eventManagerName,
                    Timestamp = withdrawal.CreatedAt,
                    RelatedEntityId = withdrawal.TransactionId.ToString(),
                    RelatedEntityType = "Withdrawal"
                });
            }
            
            return result.OrderByDescending(x => x.Timestamp).Take(limit).ToList();
        }

        public async Task<List<EventManagerActivityDto>> GetRecentEventManagerActivitiesAsync(string eventManagerId, int limit = 5)
        {
            // Get recent activities for this event manager
            var activities = new List<EventManagerActivityDto>();
            
            // Get recent events created by this manager
            var recentEvents = await _context.Events
                .Find(e => e.CreatedBy == eventManagerId)
                .SortByDescending(e => e.CreatedAt)
                .Limit(limit / 2)
                .ToListAsync();
                
            foreach (var evt in recentEvents)
            {
                activities.Add(new EventManagerActivityDto
                {
                    ActivityType = "EVENT_CREATED", 
                    Description = $"Created event: {evt.EventName}",
                    Timestamp = evt.CreatedAt,
                    RelatedEntityId = evt.EventId.ToString()
                });
                
                if (evt.IsApproved == EventTime.Approved && evt.ApprovedAt.HasValue)
                {
                    activities.Add(new EventManagerActivityDto
                    {
                        ActivityType = "EVENT_APPROVED",
                        Description = $"Event approved: {evt.EventName}",
                        Timestamp = evt.ApprovedAt.Value,
                        RelatedEntityId = evt.EventId.ToString()
                    });
                }
            }
            
            return activities.OrderByDescending(a => a.Timestamp).Take(limit).ToList();
        }

        #region News Analytics

        public async Task<NewsOverviewDto> GetNewsOverviewAsync(DateTime startDate, DateTime endDate)
        {
            // Get total news count
            var news = await _context.News
                .Find(Builders<News>.Filter.Empty)
                .ToListAsync();
            var totalNews = news.Count;
            var totalNewsActive = news.Count(n => n.Status == true);

            // Get news by approval status
            var pendingNews = news.Count(n => n.IsApprove == NewsStatus.Pending);

            var approvedNews = news.Count(n => n.IsApprove == NewsStatus.Approved);

            var rejectedNews = news.Count(n => n.IsApprove == NewsStatus.Rejected);
                
            var visibleNews = news.Count(n => n.Status == true && n.IsApprove == NewsStatus.Approved);
            var hiddenNews = news.Count(n => n.Status == false || n.IsApprove != NewsStatus.Approved);

            return new NewsOverviewDto
            {
                TotalNews = (int)totalNews,
                TotalNewsActive = (int)totalNewsActive,
                PendingNews = (int)pendingNews,
                ApprovedNews = (int)approvedNews,
                RejectedNews = (int)rejectedNews,
                VisibleNews = (int)visibleNews,
                HiddenNews = (int)hiddenNews,
            };
        }

        public async Task<List<NewsByStatusDto>> GetNewsByStatusAsync(DateTime startDate, DateTime endDate)
        {
            var allNews = await _context.News.Find(Builders<News>.Filter.Empty).ToListAsync();
            var totalNews = allNews.Count;
            
            var statusCounts = allNews.GroupBy(n => n.IsApprove)
                .ToDictionary(g => g.Key, g => g.Count());
            
            var result = new List<NewsByStatusDto>();
            
            foreach (var status in Enum.GetValues<NewsStatus>())
            {
                var count = statusCounts.GetValueOrDefault(status, 0);
                var percentage = totalNews > 0 ? (decimal)count / totalNews * 100 : 0;
                
                result.Add(new NewsByStatusDto
                {
                    Status = status,
                    Count = count,
                    Percentage = Math.Round(percentage, 2)
                });
            }
            
            return result.OrderByDescending(x => x.Count).ToList();
        }

        public async Task<List<NewsByEventDto>> GetNewsByEventAsync(DateTime startDate, DateTime endDate, int limit = 3)
        {
            var news = await _context.News
                .Find(Builders<News>.Filter.And(
                    Builders<News>.Filter.Ne(n => n.EventId, null),
                    Builders<News>.Filter.Gte(n => n.CreatedAt, startDate),
                    Builders<News>.Filter.Lte(n => n.CreatedAt, endDate)
                ))
                .ToListAsync();
            
            var eventGroups = news.GroupBy(n => n.EventId)
                .OrderByDescending(g => g.Count())
                .Take(limit);
            
            var result = new List<NewsByEventDto>();
            
            foreach (var group in eventGroups)
            {
                var eventId = group.Key;
                var eventNews = group.ToList();
                
                // Get event name
                var eventEntity = await _context.Events.Find(e => e.EventId.ToString() == eventId).FirstOrDefaultAsync();
                var eventName = eventEntity?.EventName ?? "Unknown Event";
                
                result.Add(new NewsByEventDto
                {
                    EventId = eventId!,
                    EventName = eventName,
                    NewsCount = eventNews.Count,
                    ApprovedCount = eventNews.Count(n => n.IsApprove == NewsStatus.Approved),
                    LastNewsDate = eventNews.Max(n => n.CreatedAt)
                });
            }
            
            return result;
        }

        public async Task<List<NewsByAuthorDto>> GetNewsByAuthorAsync(DateTime startDate, DateTime endDate, int limit = 3)
        {
            var news = await _context.News
                .Find(Builders<News>.Filter.And(
                    Builders<News>.Filter.Gte(n => n.CreatedAt, startDate),
                    Builders<News>.Filter.Lte(n => n.CreatedAt, endDate)
                ))
                .ToListAsync();
            
            var authorGroups = news.GroupBy(n => n.AuthorId)
                .OrderByDescending(g => g.Count())
                .Take(limit);
            
            var result = new List<NewsByAuthorDto>();
            
            foreach (var group in authorGroups)
            {
                var authorId = group.Key;
                var authorNews = group.ToList();
                
                // Get author name from Users/Accounts
                var authorUser = await _context.Users.Find(u => u.UserId.ToString() == authorId).FirstOrDefaultAsync();
                var authorName = authorUser?.FullName ?? "Unknown Author";
                
                var totalNews = authorNews.Count;
                var approvedNews = authorNews.Count(n => n.IsApprove == NewsStatus.Approved);
                
                result.Add(new NewsByAuthorDto
                {
                    AuthorId = authorId,
                    AuthorName = authorName,
                    TotalNews = totalNews,
                    ApprovedNews = approvedNews,
                    LastNewsDate = authorNews.Max(n => n.CreatedAt)
                });
            }
            
            return result;
        }

        public async Task<List<RecentNewsDto>> GetRecentNewsAsync(DateTime startDate, DateTime endDate, int limit = 5)
        {
            var news = await _context.News
                .Find(Builders<News>.Filter.And(
                    Builders<News>.Filter.Gte(n => n.CreatedAt, startDate),
                    Builders<News>.Filter.Lte(n => n.CreatedAt, endDate)
                ))
                .SortByDescending(n => n.CreatedAt)
                .Limit(limit)
                .ToListAsync();
            
            var result = new List<RecentNewsDto>();
            
            foreach (var newsItem in news)
            {
                // Get event name
                var eventName = "No Event";
                if (!string.IsNullOrEmpty(newsItem.EventId))
                {
                    var eventEntity = await _context.Events.Find(e => e.EventId.ToString() == newsItem.EventId).FirstOrDefaultAsync();
                    eventName = eventEntity?.EventName ?? "Unknown Event";
                }
                
                // Get author name
                var authorUser = await _context.Users.Find(u => u.UserId.ToString() == newsItem.AuthorId).FirstOrDefaultAsync();
                var authorName = authorUser?.FullName ?? "Unknown Author";
                
                result.Add(new RecentNewsDto
                {
                    NewsId = newsItem.NewsId,
                    NewsTitle = newsItem.NewsTitle,
                    EventName = eventName,
                    AuthorName = authorName,
                    Status = newsItem.IsApprove,
                    CreatedAt = newsItem.CreatedAt,
                    ApprovedAt = newsItem.IsApprove == NewsStatus.Approved ? newsItem.UpdatedAt : null
                });
            }
            
            return result;
        }

        public async Task<NewsApprovalMetricsDto> GetNewsApprovalMetricsAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        { 
            var news = await _context.News
                .Find(Builders<News>.Filter.And(
                    Builders<News>.Filter.Gte(n => n.CreatedAt, startDate),
                    Builders<News>.Filter.Lte(n => n.CreatedAt, endDate)
                ))
                .ToListAsync();

            var totalNews = news.Count;
            var pendingApprovals = news.Count(n => n.IsApprove == NewsStatus.Pending);
            var newsApproved = news.Count(n => n.IsApprove == NewsStatus.Approved);
            var newsRejected = news.Count(n => n.IsApprove == NewsStatus.Rejected);
            var visibleNews = news.Count(n => n.Status == true && n.IsApprove == NewsStatus.Approved);
            var hiddenNews = news.Count(n => n.Status == false || n.IsApprove != NewsStatus.Approved);

            // Calculate approval rate
            var totalProcessed = (newsApproved + newsRejected);
            var approvalRate = totalNews > 0 ? (decimal)newsApproved / totalProcessed * 100 : 0;
            var averageApprovalTime = news
                .Where(n => n.IsApprove == NewsStatus.Approved)
                .Select(n => (n.UpdatedAt - n.CreatedAt).TotalHours)
                .DefaultIfEmpty(0)
                .Average();

            // Generate approval trend
            var approvalTrend = await GenerateNewsApprovalTrend(startDate, endDate, groupBy);
            
            return new NewsApprovalMetricsDto
            {
                TotalNews = (int)totalNews,
                PendingApprovals = (int)pendingApprovals,
                ApprovedNews = (int)newsApproved,
                RejectedNews = (int)newsRejected,
                VisibleNews = (int)visibleNews,
                HiddenNews = (int)hiddenNews,
                ApprovalRate = Math.Round(approvalRate, 2),
                AverageApprovalTimeHours = Math.Round(averageApprovalTime, 2),
                ApprovalTrend = approvalTrend
            };
        }

        public async Task<List<NewsGrowthByPeriodDto>> GetNewsGrowthAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var result = new List<NewsGrowthByPeriodDto>();
            var current = startDate;
            
            while (current <= endDate)
            {
                var periodEnd = groupBy switch
                {
                    GroupBy.Day => current.AddDays(1),
                    GroupBy.Week => current.AddDays(7),
                    GroupBy.Month => current.AddMonths(1),
                    _ => current.AddDays(1)
                };
                
                // Count new news in this period
                var newNews = await _context.News.CountDocumentsAsync(
                    Builders<News>.Filter.And(
                        Builders<News>.Filter.Gte(n => n.CreatedAt, current),
                        Builders<News>.Filter.Lt(n => n.CreatedAt, periodEnd)
                    ));
                
                // Count total news up to this period
                var totalNews = await _context.News.CountDocumentsAsync(
                    Builders<News>.Filter.Lt(n => n.CreatedAt, periodEnd));
                
                var periodLabel = groupBy switch
                {
                    GroupBy.Day => current.ToString("MMM dd"),
                    GroupBy.Week => $"Week {GetWeekOfYear(current)}",
                    GroupBy.Month => current.ToString("MMM yyyy"),
                    _ => current.ToString("MMM dd")
                };
                
                result.Add(new NewsGrowthByPeriodDto
                {
                    Period = current,
                    NewNews = (int)newNews,
                    TotalNews = (int)totalNews,
                    PeriodLabel = periodLabel
                });
                
                current = periodEnd;
            }
            
            return result;
        }

        private async Task<List<NewsApprovalTrendDto>> GenerateNewsApprovalTrend(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var result = new List<NewsApprovalTrendDto>();
            var current = startDate;
            
            while (current <= endDate)
            {
                DateTime periodEnd;
                string periodLabel;
                
                switch (groupBy)
                {
                    case GroupBy.Hour:
                        periodEnd = current.AddHours(1);
                        periodLabel = current.ToString("MMM dd, HH:00");
                        break;
                    case GroupBy.Day:
                        periodEnd = current.AddDays(1);
                        periodLabel = current.ToString("MMM dd");
                        break;
                    case GroupBy.Week:
                        periodEnd = current.AddDays(7);
                        periodLabel = $"Week {GetWeekOfYear(current)}, {current.Year}";
                        break;
                    case GroupBy.Month:
                        periodEnd = current.AddMonths(1);
                        periodLabel = current.ToString("MMM yyyy");
                        break;
                    case GroupBy.Year:
                        periodEnd = current.AddYears(1);
                        periodLabel = current.ToString("yyyy");
                        break;
                    default:
                        periodEnd = current.AddDays(1);
                        periodLabel = current.ToString("MMM dd");
                        break;
                }
                
                // Count approved news in this period
                var approved = await _context.News.CountDocumentsAsync(
                    Builders<News>.Filter.And(
                        Builders<News>.Filter.Eq(n => n.IsApprove, NewsStatus.Approved),
                        Builders<News>.Filter.Gte(n => n.UpdatedAt, current),
                        Builders<News>.Filter.Lt(n => n.UpdatedAt, periodEnd)
                    ));
                
                // Count rejected news in this period
                var rejected = await _context.News.CountDocumentsAsync(
                    Builders<News>.Filter.And(
                        Builders<News>.Filter.Eq(n => n.IsApprove, NewsStatus.Rejected),
                        Builders<News>.Filter.Gte(n => n.UpdatedAt, current),
                        Builders<News>.Filter.Lt(n => n.UpdatedAt, periodEnd)
                    ));
                
                // Count pending news created in this period
                var pending = await _context.News.CountDocumentsAsync(
                    Builders<News>.Filter.And(
                        Builders<News>.Filter.Eq(n => n.IsApprove, NewsStatus.Pending),
                        Builders<News>.Filter.Gte(n => n.CreatedAt, current),
                        Builders<News>.Filter.Lt(n => n.CreatedAt, periodEnd)
                    ));
                
                result.Add(new NewsApprovalTrendDto
                {
                    Period = current,
                    Approved = (int)approved,
                    Rejected = (int)rejected,
                    Pending = (int)pending,
                    PeriodLabel = periodLabel
                });
                
                current = periodEnd;
            }
            
            return result;
        }

        #endregion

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