using Data.Mongo;using Data.Mongo.Entities;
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
            // 1. Các truy vấn cần filter theo thời gian
            var userFilter = Builders<User>.Filter.And(
                Builders<User>.Filter.Gte(u => u.CreatedAt, startDate),
                Builders<User>.Filter.Lte(u => u.CreatedAt, endDate));
            var eventFilter = Builders<Event>.Filter.And(
                Builders<Event>.Filter.Gte(e => e.CreatedAt, startDate),
                Builders<Event>.Filter.Lte(e => e.CreatedAt, endDate));
            var newsFilter = Builders<News>.Filter.And(
                Builders<News>.Filter.Gte(n => n.CreatedAt, startDate),
                Builders<News>.Filter.Lte(n => n.CreatedAt, endDate));
            var ticketFilter = Builders<Ticket>.Filter.And(
                Builders<Ticket>.Filter.Gte(t => t.CreatedAt, startDate),
                Builders<Ticket>.Filter.Lte(t => t.CreatedAt, endDate));

            // 2. Các truy vấn song song
            var totalUsersTask = _context.Users.CountDocumentsAsync(userFilter);
            var totalActiveAccountsTask = _context.Accounts.CountDocumentsAsync(
                    Builders<Account>.Filter.Eq(a => a.IsActive, true)
            );
            var totalEventsTask = _context.Events.CountDocumentsAsync(eventFilter);
            var totalNewsTask = _context.News.CountDocumentsAsync(newsFilter);
            var totalTicketsOfAllEventTask = _context.Tickets.CountDocumentsAsync(ticketFilter);

            // 3. Tổng doanh thu (aggregation pipeline)
            var revenueAggTask = _context.Payments.Aggregate()
            .Match(Builders<Payment>.Filter.And(
                Builders<Payment>.Filter.Eq(p => p.PaymentStatus, PaymentStatus.Success),
                Builders<Payment>.Filter.Ne(p => p.PaidAt, null),
                Builders<Payment>.Filter.Gte(p => p.PaidAt, startDate),
                Builders<Payment>.Filter.Lte(p => p.PaidAt, endDate)
            ))
            .Group(new BsonDocument { { "_id", BsonNull.Value }, { "total", new BsonDocument("$sum", "$amount") }, { "orderIds", new BsonDocument("$addToSet", "$orderId") } })
            .FirstOrDefaultAsync();

            // 4. Các trường trạng thái hiện tại (không filter thời gian)
            var pendingWithdrawalsTask = _context.FundTransactions.CountDocumentsAsync(Builders<FundTransaction>.Filter.And(
                Builders<FundTransaction>.Filter.Eq(ft => ft.TransactionType, TransactionType.Payout),
                Builders<FundTransaction>.Filter.Eq(ft => ft.TransactionStatus, TransactionStatus.Pending)
            ));
            var pendingEventApprovalsTask = _context.Events.CountDocumentsAsync(
                Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Pending));
            var pendingNewsApprovalsTask = _context.News.CountDocumentsAsync(
                Builders<News>.Filter.Eq(n => n.IsApprove, NewsStatus.Pending));
            var activeNewsTask = _context.News.CountDocumentsAsync(
                Builders<News>.Filter.And(
                    Builders<News>.Filter.Eq(n => n.Status, true),
                    Builders<News>.Filter.Gte(n => n.UpdatedAt, startDate),
                    Builders<News>.Filter.Lte(n => n.UpdatedAt, endDate)));
            var activeEventsTask = _context.Events.CountDocumentsAsync(
                Builders<Event>.Filter.And(
                Builders<Event>.Filter.Eq(e => e.IsActive, true),
                Builders<Event>.Filter.Eq(e => e.IsCancelled, false),
                Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Approved),
                Builders<Event>.Filter.Gte(e => e.ApprovedAt, startDate),
                Builders<Event>.Filter.Lte(e => e.ApprovedAt, endDate)));
            var completedEventsTask = _context.Events.CountDocumentsAsync(
                Builders<Event>.Filter.And(
                Builders<Event>.Filter.Eq(e => e.IsCancelled, false),
                Builders<Event>.Filter.Eq(e => e.IsApproved, EventTime.Approved),
                Builders<Event>.Filter.Lt(e => e.EndAt, endDate)));
            var pendingReportApprovalsTask = _context.Reports.CountDocumentsAsync(
                Builders<Report>.Filter.Eq(r => r.Status, Data.Mongo.Entities.ReportStatus.Pending));

            await Task.WhenAll(
                totalUsersTask, totalActiveAccountsTask, totalEventsTask, totalNewsTask, totalTicketsOfAllEventTask,
                revenueAggTask, pendingWithdrawalsTask, pendingEventApprovalsTask, pendingNewsApprovalsTask,
                activeNewsTask, activeEventsTask, completedEventsTask, pendingReportApprovalsTask
            );

            // 5. Tổng doanh thu và tổng ticket bán ra (aggregation pipeline)
            var revenueAgg = revenueAggTask.Result;
            decimal totalRevenue = revenueAgg != null && revenueAgg.Contains("total") ? revenueAgg["total"].ToDecimal() : 0;
            var orderIds = revenueAgg != null && revenueAgg.Contains("orderIds") ? revenueAgg["orderIds"].AsBsonArray.Select(x => x.AsString).ToList() : new List<string>();
            int totalTickets = 0;
            if (orderIds.Count > 0)
            {
                var ticketSoldAgg = await _context.TicketOrders.Aggregate()
                    .Match(Builders<TicketOrder>.Filter.In(o => o.OrderId, orderIds))
                    .Unwind<TicketOrder, BsonDocument>(x => x.Items)
                    .Group(new BsonDocument { { "_id", BsonNull.Value }, { "total", new BsonDocument("$sum", "$items.quantity") } })
                    .FirstOrDefaultAsync();
                totalTickets = ticketSoldAgg != null && ticketSoldAgg.Contains("total") ? ticketSoldAgg["total"].ToInt32() : 0;
            }
            var platformRevenue = totalRevenue * 0.01m;

            return new SystemOverviewDto
            {
                TotalUsers = (int)totalUsersTask.Result,
                TotalEvents = (int)totalEventsTask.Result,
                TotalTicketsSold = totalTickets,
                TotalRevenue = totalRevenue,
                PlatformRevenue = platformRevenue,
                PendingWithdrawals = (int)pendingWithdrawalsTask.Result,
                PendingEventApprovals = (int)pendingEventApprovalsTask.Result,
                ActiveEvents = (int)activeEventsTask.Result,
                CompletedEvents = (int)completedEventsTask.Result,
                PendingNewsApprovals = (int)pendingNewsApprovalsTask.Result,
                ActiveNews = (int)activeNewsTask.Result,
                ActiveUsers = (int)totalActiveAccountsTask.Result,
                TotalNews = (int)totalNewsTask.Result,
                TotalTickets = (int)totalTicketsOfAllEventTask.Result,
                PendingReports = (int)pendingReportApprovalsTask.Result,
            };
        }

        public async Task<List<RevenueByPeriodDto>> GetRevenueTimelineAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            // Sử dụng aggregation pipeline để chỉ lấy các mốc có giao dịch
            var groupId = groupBy switch
            {
                GroupBy.Hour => new BsonDocument {
                    { "year", new BsonDocument("$year", "$paidAt") },
                    { "month", new BsonDocument("$month", "$paidAt") },
                    { "day", new BsonDocument("$dayOfMonth", "$paidAt") },
                    { "hour", new BsonDocument("$hour", "$paidAt") }
                },
                GroupBy.Day => new BsonDocument {
                    { "year", new BsonDocument("$year", "$paidAt") },
                    { "month", new BsonDocument("$month", "$paidAt") },
                    { "day", new BsonDocument("$dayOfMonth", "$paidAt") }
                },
                GroupBy.Week => new BsonDocument {
                    { "year", new BsonDocument("$year", "$paidAt") },
                    { "week", new BsonDocument("$week", "$paidAt") }
                },
                GroupBy.Month => new BsonDocument {
                    { "year", new BsonDocument("$year", "$paidAt") },
                    { "month", new BsonDocument("$month", "$paidAt") }
                },
                GroupBy.Year => new BsonDocument {
                    { "year", new BsonDocument("$year", "$paidAt") }
                },
                _ => new BsonDocument {
                    { "year", new BsonDocument("$year", "$paidAt") },
                    { "month", new BsonDocument("$month", "$paidAt") },
                    { "day", new BsonDocument("$dayOfMonth", "$paidAt") }
                }
            };

            var pipeline = new List<BsonDocument>
            {
                new BsonDocument("$match", new BsonDocument {
                    { "paidAt", new BsonDocument {
                        { "$gte", startDate },
                        { "$lte", endDate }
                    }},
                    { "paymentStatus", PaymentStatus.Success.ToString() }
                }),
                new BsonDocument("$group", new BsonDocument {
                    { "_id", groupId },
                    { "revenue", new BsonDocument("$sum", "$amount") },
                    { "transactionCount", new BsonDocument("$sum", 1) }
                }),
                new BsonDocument("$sort", new BsonDocument("_id", 1))
            };

            var aggResult = await _context.Payments.Aggregate<BsonDocument>(pipeline).ToListAsync();
            var result = new List<RevenueByPeriodDto>();
            foreach (var doc in aggResult)
            {
                var id = doc["_id"].AsBsonDocument;
                DateTime period = ParsePeriodFromBson(id, groupBy);
                string periodLabel = FormatPeriodLabel(period, groupBy);
                decimal revenue = doc.Contains("revenue") ? doc["revenue"].ToDecimal() : 0;
                int transactionCount = doc.Contains("transactionCount") ? doc["transactionCount"].ToInt32() : 0;
                decimal platformFee = revenue * 0.01m;
                result.Add(new RevenueByPeriodDto
                {
                    Period = period,
                    Revenue = revenue,
                    PlatformFee = platformFee,
                    TransactionCount = transactionCount,
                    PeriodLabel = periodLabel
                });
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
            // Tổng user (all-time)
            var totalUsersTask = _context.Users.CountDocumentsAsync(FilterDefinition<User>.Empty);
            // User mới trong filter
            var newUsersTask = _context.Users.CountDocumentsAsync(
                Builders<User>.Filter.And(
                    Builders<User>.Filter.Gte(u => u.CreatedAt, startDate),
                    Builders<User>.Filter.Lte(u => u.CreatedAt, endDate)
                ));
            // Tổng account active/inactive
            var activeAccountsTask = _context.Accounts.CountDocumentsAsync(Builders<Account>.Filter.Eq(a => a.IsActive, true));
            var inactiveAccountsTask = _context.Accounts.CountDocumentsAsync(Builders<Account>.Filter.Eq(a => a.IsActive, false));
            // Online users
            var onlineAccountsTask = _context.Accounts.CountDocumentsAsync(Builders<Account>.Filter.Eq(a => a.IsOnline, true));
            // Group by role
            var accountsTask = _context.Accounts.Find(FilterDefinition<Account>.Empty).ToListAsync();

            // 1. Aggregation pipeline cho newUsers theo ngày/tuần/tháng
            var groupId = groupBy switch
            {
                GroupBy.Day => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") },
                    { "month", new BsonDocument("$month", "$createdAt") },
                    { "day", new BsonDocument("$dayOfMonth", "$createdAt") }
                },
                GroupBy.Week => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") },
                    { "week", new BsonDocument("$week", "$createdAt") }
                },
                GroupBy.Month => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") },
                    { "month", new BsonDocument("$month", "$createdAt") }
                },
                GroupBy.Year => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") }
                },
                _ => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") },
                    { "month", new BsonDocument("$month", "$createdAt") },
                    { "day", new BsonDocument("$dayOfMonth", "$createdAt") }
                }
            };
            var newUsersAgg = await _context.Users.Aggregate()
                .Match(Builders<User>.Filter.And(
                    Builders<User>.Filter.Gte(u => u.CreatedAt, startDate),
                    Builders<User>.Filter.Lte(u => u.CreatedAt, endDate)
                ))
                .Group(new BsonDocument {
                    { "_id", groupId },
                    { "count", new BsonDocument("$sum", 1) }
                })
                .Sort(new BsonDocument("_id", 1))
                .ToListAsync();

            // 2. Aggregation pipeline cho activeUsers (LastActiveAt) theo ngày/tuần/tháng
            var groupIdActive = groupBy switch
            {
                GroupBy.Day => new BsonDocument {
                    { "year", new BsonDocument("$year", "$lastActiveAt") },
                    { "month", new BsonDocument("$month", "$lastActiveAt") },
                    { "day", new BsonDocument("$dayOfMonth", "$lastActiveAt") }
                },
                GroupBy.Week => new BsonDocument {
                    { "year", new BsonDocument("$year", "$lastActiveAt") },
                    { "week", new BsonDocument("$week", "$lastActiveAt") }
                },
                GroupBy.Month => new BsonDocument {
                    { "year", new BsonDocument("$year", "$lastActiveAt") },
                    { "month", new BsonDocument("$month", "$lastActiveAt") }
                },
                GroupBy.Year => new BsonDocument {
                    { "year", new BsonDocument("$year", "$lastActiveAt") }
                },
                _ => new BsonDocument {
                    { "year", new BsonDocument("$year", "$lastActiveAt") },
                    { "month", new BsonDocument("$month", "$lastActiveAt") },
                    { "day", new BsonDocument("$dayOfMonth", "$lastActiveAt") }
                }
            };
            var activeUsersAgg = await _context.Accounts.Aggregate()
                .Match(Builders<Account>.Filter.And(
                    Builders<Account>.Filter.Gte(a => a.LastActiveAt, startDate),
                    Builders<Account>.Filter.Lte(a => a.LastActiveAt, endDate)
                ))
                .Group(new BsonDocument {
                    { "_id", groupIdActive },
                    { "count", new BsonDocument("$sum", 1) }
                })
                .Sort(new BsonDocument("_id", 1))
                .ToListAsync();

            var inactiveUsersAgg = await _context.Accounts.Aggregate()
                .Match(Builders<Account>.Filter.And(
                    Builders<Account>.Filter.Eq(a => a.IsActive, false),
                    Builders<Account>.Filter.Gte(a => a.LastActiveAt, startDate),
                    Builders<Account>.Filter.Lte(a => a.LastActiveAt, endDate)
                ))
                .Group(new BsonDocument {
                    { "_id", groupIdActive },
                    { "count", new BsonDocument("$sum", 1) }
                })
                .Sort(new BsonDocument("_id", 1))
                .ToListAsync();

            // 3. Build growthChart bằng cách merge 2 kết quả aggregation
            var growthChart = new List<UserGrowthByPeriodDto>();
            var periodMap = new Dictionary<string, UserGrowthByPeriodDto>();
            // Helper để build key cho từng period
            Func<BsonDocument, string> getKey = idDoc => idDoc.ToJson();
            // Helper để build period label
            Func<BsonDocument, string> getLabel = idDoc =>
            {
                if (groupBy == GroupBy.Day)
                    return $"{idDoc["month"]}/{idDoc["day"]}";
                if (groupBy == GroupBy.Month)
                    return $"{idDoc["month"]}/{idDoc["year"]}";
                if (groupBy == GroupBy.Year)
                    return $"{idDoc["year"]}";
                if (groupBy == GroupBy.Week)
                    return $"Week {idDoc["week"]}, {idDoc["year"]}";
                return idDoc.ToJson();
            };
            // Add newUsers
            foreach (var doc in newUsersAgg)
            {
                var key = getKey(doc["_id"].AsBsonDocument);
                periodMap[key] = new UserGrowthByPeriodDto
                {
                    Period = startDate, // có thể tính lại nếu cần
                    PeriodLabel = getLabel(doc["_id"].AsBsonDocument),
                    NewUsers = doc["count"].ToInt32(),
                    NewActiveUsers = 0,
                    TotalUsers = 0
                };
            }
            // Add activeUsers
            foreach (var doc in activeUsersAgg)
            {
                var key = getKey(doc["_id"].AsBsonDocument);
                if (!periodMap.ContainsKey(key))
                {
                    periodMap[key] = new UserGrowthByPeriodDto
                    {
                        Period = startDate,
                        PeriodLabel = getLabel(doc["_id"].AsBsonDocument),
                        NewUsers = 0,
                        NewActiveUsers = doc["count"].ToInt32(),
                        TotalUsers = 0
                    };
                }
                else
                {
                    periodMap[key].NewActiveUsers = doc["count"].ToInt32();
                }
            }
            // (Optional) Tính TotalUsers tích lũy nếu cần
            var sortedPeriods = periodMap.OrderBy(x => x.Key).ToList();
            int runningTotal = 0;
            foreach (var item in sortedPeriods)
            {
                runningTotal += item.Value.NewUsers;
                item.Value.TotalUsers = runningTotal;
                growthChart.Add(item.Value);
            }

            await Task.WhenAll(totalUsersTask, newUsersTask, activeAccountsTask, inactiveAccountsTask, onlineAccountsTask, accountsTask);
            var accounts = accountsTask.Result;
            var usersByRole = accounts.GroupBy(a => a.Role.ToString()).ToDictionary(g => g.Key, g => g.Count());
            return new UserGrowthDto
            {
                NewUsers = (int)newUsersTask.Result,
                TotalUsers = (int)totalUsersTask.Result,
                ActiveNewUsers = (int)activeUsersAgg.Count,
                GrowthChart = growthChart,
                InactiveNewUsers = (int)inactiveUsersAgg.Count,
                UsersByRole = usersByRole,
                OnlineUsers = (int)onlineAccountsTask.Result,
                ActiveUsers = (int)activeAccountsTask.Result,
                InactiveUsers = (int)inactiveAccountsTask.Result
            };
        }

        public async Task<UserDemographicsDto> GetUserDemographicsAsync(DateTime startDate, DateTime endDate)
        {
            // Lấy toàn bộ user (có thể tối ưu bằng aggregation nếu dữ liệu lớn)
            var users = await _context.Users.Find(FilterDefinition<User>.Empty).ToListAsync();
            // Group by gender
            var usersByGender = users.GroupBy(u => u.Gender.ToString()).ToDictionary(g => g.Key, g => g.Count());
            // Group by location
            var usersByLocation = users.Where(u => !string.IsNullOrEmpty(u.Location)).GroupBy(u => u.Location!).ToDictionary(g => g.Key, g => g.Count());
            // Group by age group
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
            // Average age
            var usersWithAge = users.Where(u => u.Dob.HasValue).ToList();
            var averageAge = usersWithAge.Any() ? usersWithAge.Average(u => currentYear - u.Dob!.Value.Year) : 0;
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
            // DAU/WAU/MAU
            var dailyActiveUsersTask = _context.Accounts.CountDocumentsAsync(Builders<Account>.Filter.Gte(a => a.LastActiveAt, today));
            var weeklyActiveUsersTask = _context.Accounts.CountDocumentsAsync(Builders<Account>.Filter.Gte(a => a.LastActiveAt, weekAgo));
            var monthlyActiveUsersTask = _context.Accounts.CountDocumentsAsync(Builders<Account>.Filter.Gte(a => a.LastActiveAt, monthAgo));
            // Activity trend (group by ngày)
            var activityTrend = new List<UserActivityByPeriodDto>();
            var current = startDate;
            while (current <= endDate)
            {
                var nextDay = current.AddDays(1);
                var activeUsers = await _context.Accounts.CountDocumentsAsync(
                    Builders<Account>.Filter.And(
                        Builders<Account>.Filter.Gte(a => a.LastActiveAt, current),
                        Builders<Account>.Filter.Lt(a => a.LastActiveAt, nextDay)
                    ));
                var newUsers = await _context.Users.CountDocumentsAsync(
                    Builders<User>.Filter.And(
                        Builders<User>.Filter.Gte(u => u.CreatedAt, current),
                        Builders<User>.Filter.Lt(u => u.CreatedAt, nextDay)
                    ));
                activityTrend.Add(new UserActivityByPeriodDto
                {
                    Period = current,
                    ActiveUsers = (int)activeUsers,
                    NewUsers = (int)newUsers,
                    PeriodLabel = current.ToString("MMM dd")
                });
                current = nextDay;
            }
            await Task.WhenAll(dailyActiveUsersTask, weeklyActiveUsersTask, monthlyActiveUsersTask);
            return new UserActivityDto
            {
                DailyActiveUsers = (int)dailyActiveUsersTask.Result,
                WeeklyActiveUsers = (int)weeklyActiveUsersTask.Result,
                MonthlyActiveUsers = (int)monthlyActiveUsersTask.Result,
                ActivityTrend = activityTrend
            };
        }

        public async Task<EventOverviewDto> GetEventOverviewAsync(DateTime startDate, DateTime endDate)
        {
            var now = DateTime.UtcNow;
            // Aggregation pipeline với $facet để gom tất cả count vào 1 truy vấn
            var overviewFacet = new BsonDocument("$facet", new BsonDocument
            {
                { "totalEvents", new BsonArray {
                    new BsonDocument("$count", "count")
                }},
                { "totalActiveEvents", new BsonArray {
                    new BsonDocument("$match", new BsonDocument {
                        { "isActive", true },
                        { "isCancelled", false },
                        { "isApproved", "Approved" },
                        { "startAt", new BsonDocument("$lte", now) },
                        { "endAt", new BsonDocument("$gt", now) }
                    }),
                    new BsonDocument("$count", "count")
                }},
                { "completedEvents", new BsonArray {
                    new BsonDocument("$match", new BsonDocument {
                        { "isApproved", "Approved" },
                        { "isCancelled", false },
                        { "endAt", new BsonDocument("$lt", now) }
                    }),
                    new BsonDocument("$count", "count")
                }},
                { "pendingEvents", new BsonArray {
                    new BsonDocument("$match", new BsonDocument("isApproved", "Pending")),
                    new BsonDocument("$count", "count")
                }},
                { "rejectedEvents", new BsonArray {
                    new BsonDocument("$match", new BsonDocument {
                        { "isCancelled", false },
                        { "isApproved", "Rejected" }
                    }),
                    new BsonDocument("$count", "count")
                }},
                { "cancelledEvents", new BsonArray {
                    new BsonDocument("$match", new BsonDocument("isCancelled", true)),
                    new BsonDocument("$count", "count")
                }},
                { "upcomingEvents", new BsonArray {
                    new BsonDocument("$match", new BsonDocument {
                        { "isApproved", "Approved" },
                        { "isActive", true },
                        { "isCancelled", false },
                        { "startAt", new BsonDocument("$gt", now) }
                    }),
                    new BsonDocument("$count", "count")
                }},
                { "ongoingEvents", new BsonArray {
                    new BsonDocument("$match", new BsonDocument {
                        { "isApproved", "Approved" },
                        { "isActive", true },
                        { "isCancelled", false },
                        { "startAt", new BsonDocument("$lte", now) },
                        { "endAt", new BsonDocument("$gt", now) }
                    }),
                    new BsonDocument("$count", "count")
                }}
            });
            // Filtered facet
            var eventFilter = new BsonDocument {
                { "createdAt", new BsonDocument {
                    { "$gte", startDate },
                    { "$lte", endDate }
                }}
            };
            var filteredFacet = new BsonDocument("$facet", new BsonDocument
            {
                { "totalEventsFilter", new BsonArray {
                    new BsonDocument("$match", eventFilter),
                    new BsonDocument("$count", "count")
                }},
                { "totalActiveEventsFilter", new BsonArray {
                    new BsonDocument("$match", eventFilter),
                    new BsonDocument("$match", new BsonDocument {
                        { "isActive", true },
                        { "isCancelled", false },
                        { "isApproved", "Approved" },
                        { "startAt", new BsonDocument("$lte", now) },
                        { "endAt", new BsonDocument("$gt", now) }
                    }),
                    new BsonDocument("$count", "count")
                }},
                { "completedEventsFilter", new BsonArray {
                    new BsonDocument("$match", eventFilter),
                    new BsonDocument("$match", new BsonDocument {
                        { "isApproved", "Approved" },
                        { "isCancelled", false },
                        { "endAt", new BsonDocument("$lt", now) }
                    }),
                    new BsonDocument("$count", "count")
                }},
                { "pendingEventsFilter", new BsonArray {
                    new BsonDocument("$match", eventFilter),
                    new BsonDocument("$match", new BsonDocument("isApproved", "Pending")),
                    new BsonDocument("$count", "count")
                }},
                { "rejectedEventsFilter", new BsonArray {
                    new BsonDocument("$match", eventFilter),
                    new BsonDocument("$match", new BsonDocument {
                        { "isCancelled", false },
                        { "isApproved", "Rejected" }
                    }),
                    new BsonDocument("$count", "count")
                }},
                { "cancelledEventsFilter", new BsonArray {
                    new BsonDocument("$match", eventFilter),
                    new BsonDocument("$match", new BsonDocument("isCancelled", true)),
                    new BsonDocument("$count", "count")
                }},
                { "upcomingEventsFilter", new BsonArray {
                    new BsonDocument("$match", eventFilter),
                    new BsonDocument("$match", new BsonDocument {
                        { "isApproved", "Approved" },
                        { "isActive", true },
                        { "isCancelled", false },
                        { "startAt", new BsonDocument("$gt", now) }
                    }),
                    new BsonDocument("$count", "count")
                }},
                { "ongoingEventsFilter", new BsonArray {
                    new BsonDocument("$match", eventFilter),
                    new BsonDocument("$match", new BsonDocument {
                        { "isApproved", "Approved" },
                        { "isActive", true },
                        { "isCancelled", false },
                        { "startAt", new BsonDocument("$lte", now) },
                        { "endAt", new BsonDocument("$gt", now) }
                    }),
                    new BsonDocument("$count", "count")
                }}
            });
            // Chạy 2 pipeline song song (overview + filtered)
            var overviewResultTask = _context.Events.Aggregate<BsonDocument>(new[] { overviewFacet }).FirstOrDefaultAsync();
            var filteredResultTask = _context.Events.Aggregate<BsonDocument>(new[] { filteredFacet }).FirstOrDefaultAsync();
            // Average ticket price (project chỉ lấy TicketPrice)
            var tickets = await _context.Tickets.Find(FilterDefinition<Ticket>.Empty)
                .Project(t => new { t.TicketPrice })
                .ToListAsync();
            var averageTicketPrice = tickets.Any() ? tickets.Average(t => t.TicketPrice) : 0;
            // Average event duration (project chỉ lấy StartAt, EndAt)
            var events = await _context.Events.Find(FilterDefinition<Event>.Empty)
                .Project(e => new { e.StartAt, e.EndAt })
                .ToListAsync();
            var averageEventDuration = events.Any() ? events.Average(e => (e.EndAt - e.StartAt).TotalHours) : 0;
            await Task.WhenAll(overviewResultTask, filteredResultTask);
            var overviewResult = overviewResultTask.Result;
            var filteredResult = filteredResultTask.Result;
            // Helper để lấy count từ facet
            int GetFacetCount(BsonDocument doc, string facet) =>
                doc[facet].AsBsonArray.Any() ? doc[facet].AsBsonArray[0]["count"].ToInt32() : 0;
            return new EventOverviewDto
            {
                // Overview (all-time)
                TotalEvents = GetFacetCount(overviewResult, "totalEvents"),
                TotalActiveEvents = GetFacetCount(overviewResult, "totalActiveEvents"),
                CompletedEvents = GetFacetCount(overviewResult, "completedEvents"),
                PendingEvents = GetFacetCount(overviewResult, "pendingEvents"),
                RejectedEvents = GetFacetCount(overviewResult, "rejectedEvents"),
                CancelledEvents = GetFacetCount(overviewResult, "cancelledEvents"),
                AverageTicketPrice = averageTicketPrice,
                AverageEventDuration = averageEventDuration,
                UpcomingEvents = GetFacetCount(overviewResult, "upcomingEvents"),
                OngoingEvents = GetFacetCount(overviewResult, "ongoingEvents"),
                // Filtered (theo thời gian)
                TotalEventsFilter = GetFacetCount(filteredResult, "totalEventsFilter"),
                TotalActiveEventsFilter = GetFacetCount(filteredResult, "totalActiveEventsFilter"),
                CompletedEventsFilter = GetFacetCount(filteredResult, "completedEventsFilter"),
                PendingEventsFilter = GetFacetCount(filteredResult, "pendingEventsFilter"),
                RejectedEventsFilter = GetFacetCount(filteredResult, "rejectedEventsFilter"),
                CancelledEventsFilter = GetFacetCount(filteredResult, "cancelledEventsFilter"),
                UpcomingEventsFilter = GetFacetCount(filteredResult, "upcomingEventsFilter"),
                OngoingEventsFilter = GetFacetCount(filteredResult, "ongoingEventsFilter")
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
            // 1. Aggregation pipeline trên Payments để lấy revenue, tickets sold theo EventId
            var pipeline = new[]
            {
                new BsonDocument("$match", new BsonDocument {
                    { "paymentStatus", "Success" },
                    { "paidAt", new BsonDocument {
                    { "$gte", startDate },
                    { "$lte", endDate }
                    }}
                }),
                new BsonDocument("$lookup", new BsonDocument {
                    { "from", "TicketOrders" },
                    { "localField", "orderId" },
                    { "foreignField", "_id" },
                    { "as", "order" }
                }),
                new BsonDocument("$unwind", "$order"),
                new BsonDocument("$group", new BsonDocument {
                    { "_id", "$order.eventId" },
                    { "revenue", new BsonDocument("$sum", "$amount") },
                    { "ticketsSold", new BsonDocument("$sum", new BsonDocument("$sum", "$order.items.quantity")) }
                }),
                new BsonDocument("$sort", new BsonDocument("revenue", -1)),
                new BsonDocument("$limit", limit)
            };
            var aggResult = await _context.Payments.Aggregate<BsonDocument>(pipeline).ToListAsync();
            var eventIds = aggResult.Select(x => x["_id"].AsString).ToList();
            // Chuyển eventIds (string) sang Guid để lấy Event
            var eventGuids = eventIds
                .Select(id => Guid.TryParse(id, out var guid) ? guid : Guid.Empty)
                .Where(guid => guid != Guid.Empty)
                .ToList();
            var events = await _context.Events
                .Find(Builders<Event>.Filter.In(e => e.EventId, eventGuids))
                    .ToListAsync();
            // Lấy tickets theo eventIds (string)
            var ticketsDict = (await _context.Tickets
                .Find(Builders<Ticket>.Filter.In(t => t.EventId, eventIds))
                .ToListAsync())
                .GroupBy(t => t.EventId)
                .ToDictionary(g => g.Key, g => g.ToList());
            // Map vào DTO
            var result = aggResult.Select(x => {
                var eventId = x["_id"].AsString;
                var eventGuid = Guid.TryParse(eventId, out var guid) ? guid : Guid.Empty;
                var evt = events.FirstOrDefault(e => e.EventId == eventGuid);
                var totalTickets = ticketsDict.ContainsKey(eventId) ? ticketsDict[eventId].Sum(t => t.QuantityAvailable) : 0;
                var soldPercentage = totalTickets > 0 ? (decimal)x["ticketsSold"].ToInt32() / totalTickets * 100 : 0;
                var eventManagerName = evt != null ? GetEventManagerNameAsync(evt.CreatedBy).GetAwaiter().GetResult() : "";
                return new EventPerformanceDto
                {
                    EventId = evt?.EventId ?? Guid.Empty,
                    EventName = evt?.EventName ?? "",
                    EventManagerName = eventManagerName,
                    Revenue = x["revenue"].ToDecimal(),
                    TicketsSold = x["ticketsSold"].ToInt32(),
                    TotalTickets = totalTickets,
                    SoldPercentage = Math.Round(soldPercentage, 2),
                    EventDate = evt?.StartAt ?? DateTime.MinValue,
                    Status = evt != null ? GetEventStatus(evt) : EventStatus.Draft
                };
            }).ToList();
            return result;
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
                NewEvents = (int)events.Count,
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
            // Build aggregation pipeline group by period
            var groupId = groupBy switch
            {
                GroupBy.Day => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") },
                    { "month", new BsonDocument("$month", "$createdAt") },
                    { "day", new BsonDocument("$dayOfMonth", "$createdAt") }
                },
                GroupBy.Week => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") },
                    { "week", new BsonDocument("$week", "$createdAt") }
                },
                GroupBy.Month => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") },
                    { "month", new BsonDocument("$month", "$createdAt") }
                },
                GroupBy.Year => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") }
                },
                _ => new BsonDocument {
                    { "year", new BsonDocument("$year", "$createdAt") },
                    { "month", new BsonDocument("$month", "$createdAt") },
                    { "day", new BsonDocument("$dayOfMonth", "$createdAt") }
                }
            };
            var pipeline = new List<BsonDocument>
            {
                new BsonDocument("$match", new BsonDocument {
                    { "createdAt", new BsonDocument {
                        { "$gte", startDate },
                        { "$lte", endDate }
                    }}
                }),
                new BsonDocument("$group", new BsonDocument {
                    { "_id", groupId },
                    { "newEvents", new BsonDocument("$sum", 1) },
                    { "approved", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray {
                        new BsonDocument("$eq", new BsonArray { "$isApproved", "Approved" }), 1, 0 })) },
                    { "rejected", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray {
                        new BsonDocument("$eq", new BsonArray { "$isApproved", "Rejected" }), 1, 0 })) },
                    { "pending", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray {
                        new BsonDocument("$eq", new BsonArray { "$isApproved", "Pending" }), 1, 0 })) }
                }),
                new BsonDocument("$sort", new BsonDocument("_id", 1))
            };
            var aggResult = await _context.Events.Aggregate<BsonDocument>(pipeline).ToListAsync();
            // Map trực tiếp kết quả aggregation sang DTO, không fill ngày trống, periodLabel đẹp hơn
            var trend = aggResult.Select(doc => {
                var id = doc["_id"].AsBsonDocument;
                string periodLabel;
                if (id.Contains("year") && id.Contains("month") && id.Contains("day"))
                    periodLabel = $"{id["year"]}-{id["month"].ToString().PadLeft(2, '0')}-{id["day"].ToString().PadLeft(2, '0')}";
                else if (id.Contains("year") && id.Contains("month"))
                    periodLabel = $"{id["year"]}-{id["month"].ToString().PadLeft(2, '0')}";
                else if (id.Contains("year"))
                    periodLabel = $"{id["year"]}";
                else
                    periodLabel = id.ToJson();
                return new EventApprovalTrendDto
                {
                    Period = startDate, // hoặc tính lại từ doc["_id"] nếu cần
                    NewEvents = doc.GetValue("newEvents", 0).ToInt32(),
                    Approved = doc.GetValue("approved", 0).ToInt32(),
                    Rejected = doc.GetValue("rejected", 0).ToInt32(),
                    Pending = doc.GetValue("pending", 0).ToInt32(),
                    PeriodLabel = periodLabel
                };
            }).ToList();
            return trend;
        }

        public async Task<FinancialOverviewDto> GetFinancialOverviewAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var now = DateTime.UtcNow;
            var minTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            // 1. Revenue (gross, net, fee) - all-time & filter
            var revenueAllTimeTask = GetRevenueGrossNetFeeAsync(minTime, now);
            var revenueFilterTask = GetRevenueGrossNetFeeAsync(startDate, endDate);

            // 2. Revenue timeline (filter)
            var revenueTimelineTask = GetRevenueTimelineAsync(startDate, endDate, groupBy);

            // 3. Top events by revenue (filter)
            var topEventsByRevenueTask = GetTopEventsByRevenueAsync(startDate, endDate, 3);

            // 4. Withdrawal statistics (all-time & filter)
            var withdrawalAllTimeTask = GetWithdrawalStatisticsAsync(minTime, now);
            var withdrawalFilterTask = GetWithdrawalStatisticsAsync(startDate, endDate);

            // 5. Platform fee breakdown (all-time & filter)
            var platformFeeAllTimeTask = GetPlatformFeeBreakdownAsync(minTime, now);
            var platformFeeFilterTask = GetPlatformFeeBreakdownAsync(startDate, endDate);

            await Task.WhenAll(
                revenueAllTimeTask, revenueFilterTask, revenueTimelineTask, topEventsByRevenueTask,
                withdrawalAllTimeTask, withdrawalFilterTask, platformFeeAllTimeTask, platformFeeFilterTask
            );

            var revenueAllTime = revenueAllTimeTask.Result;
            var revenueFilter = revenueFilterTask.Result;
            var withdrawalAllTime = withdrawalAllTimeTask.Result;
            var withdrawalFilter = withdrawalFilterTask.Result;
            var platformFeeAllTime = platformFeeAllTimeTask.Result;
            var platformFeeFilter = platformFeeFilterTask.Result;

            return new FinancialOverviewDto
            {
                TotalRevenue = revenueAllTime.Gross,
                NetRevenue = revenueAllTime.Net,
                PlatformFee = revenueAllTime.Fee,
                RevenueFilter = revenueFilter.Gross,
                NetRevenueFilter = revenueFilter.Net,
                PlatformFeeFilter = revenueFilter.Fee,
                RevenueTimeline = revenueTimelineTask.Result,
                TopEventsByRevenue = topEventsByRevenueTask.Result,
                WithdrawalStats = withdrawalFilter, // filter theo mặc định
                WithdrawalStatsAllTime = withdrawalAllTime, // all-time
                PlatformFees = platformFeeFilter, // filter theo mặc định
                PlatformFeesAllTime = platformFeeAllTime // all-time
            };
        }

        // Helper: Tính gross, net, fee bằng aggregation pipeline
        private async Task<(decimal Gross, decimal Net, decimal Fee)> GetRevenueGrossNetFeeAsync(DateTime start, DateTime end)
        {
            var pipeline = new List<BsonDocument>
            {
                new BsonDocument("$match", new BsonDocument {
                    { "paymentStatus", PaymentStatus.Success.ToString() },
                    { "paidAt", new BsonDocument { { "$gte", start }, { "$lte", end } } }
                }),
                new BsonDocument("$group", new BsonDocument {
                    { "_id", BsonNull.Value },
                    { "gross", new BsonDocument("$sum", "$amount") },
                    { "fee", new BsonDocument("$sum", new BsonDocument("$multiply", new BsonArray { "$amount", 0.01m })) }
                })
            };
            var result = await _context.Payments.Aggregate<BsonDocument>(pipeline).FirstOrDefaultAsync();
            decimal gross = result != null && result.Contains("gross") ? result["gross"].ToDecimal() : 0;
            decimal fee = result != null && result.Contains("fee") ? result["fee"].ToDecimal() : 0;
            decimal net = gross - fee;
            return (gross, net, fee);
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

        public async Task<(NewsOverviewDto overviewAllTime, NewsOverviewDto overviewFilter)> GetNewsOverviewAsync(DateTime? startDate, DateTime? endDate)
        {
            var filterStart = startDate ?? DateTime.UtcNow.AddDays(-30);
            var filterEnd = endDate ?? DateTime.UtcNow;
            var newsCollection = _context.News;

            // Pipeline cho all-time
            var allTimeFacet = new List<BsonDocument>
            {
                new BsonDocument("$facet", new BsonDocument
                {
                    { "totalNews", new BsonArray { new BsonDocument("$count", "count") } },
                    { "totalNewsActive", new BsonArray { new BsonDocument("$match", new BsonDocument("status", true)), new BsonDocument("$count", "count") } },
                    { "pendingNews", new BsonArray { new BsonDocument("$match", new BsonDocument("isApprove", NewsStatus.Pending.ToString())), new BsonDocument("$count", "count") } },
                    { "approvedNews", new BsonArray { new BsonDocument("$match", new BsonDocument("isApprove", NewsStatus.Approved.ToString())), new BsonDocument("$count", "count") } },
                    { "rejectedNews", new BsonArray { new BsonDocument("$match", new BsonDocument("isApprove", NewsStatus.Rejected.ToString())), new BsonDocument("$count", "count") } },
                    { "visibleNews", new BsonArray { new BsonDocument("$match", new BsonDocument { { "status", true }, { "isApprove", NewsStatus.Approved.ToString() } }), new BsonDocument("$count", "count") } },
                    { "hiddenNews", new BsonArray { new BsonDocument("$match", new BsonDocument { { "$or", new BsonArray { new BsonDocument("status", false), new BsonDocument("isApprove", new BsonDocument("$ne", NewsStatus.Approved.ToString())) } } }), new BsonDocument("$count", "count") } }
                })
            };

            // Pipeline cho filter
            var filterMatch = new BsonDocument {
                { "createdAt", new BsonDocument {
                    { "$gte", filterStart },
                    { "$lte", filterEnd }
                }}
            };
            var filterFacet = new List<BsonDocument>
            {
                new BsonDocument("$match", filterMatch),
                new BsonDocument("$facet", new BsonDocument
                {
                    { "totalNews", new BsonArray { new BsonDocument("$count", "count") } },
                    { "totalNewsActive", new BsonArray { new BsonDocument("$match", new BsonDocument("status", true)), new BsonDocument("$count", "count") } },
                    { "pendingNews", new BsonArray { new BsonDocument("$match", new BsonDocument("isApprove", NewsStatus.Pending.ToString())), new BsonDocument("$count", "count") } },
                    { "approvedNews", new BsonArray { new BsonDocument("$match", new BsonDocument("isApprove", NewsStatus.Approved.ToString())), new BsonDocument("$count", "count") } },
                    { "rejectedNews", new BsonArray { new BsonDocument("$match", new BsonDocument("isApprove", NewsStatus.Rejected.ToString())), new BsonDocument("$count", "count") } },
                    { "visibleNews", new BsonArray { new BsonDocument("$match", new BsonDocument { { "status", true }, { "isApprove", NewsStatus.Approved.ToString() } }), new BsonDocument("$count", "count") } },
                    { "hiddenNews", new BsonArray { new BsonDocument("$match", new BsonDocument { { "$or", new BsonArray { new BsonDocument("status", false), new BsonDocument("isApprove", new BsonDocument("$ne", NewsStatus.Approved.ToString())) } } }), new BsonDocument("$count", "count") } }
                })
            };

            var allTimeTask = newsCollection.Aggregate<BsonDocument>(allTimeFacet).FirstOrDefaultAsync();
            var filterTask = newsCollection.Aggregate<BsonDocument>(filterFacet).FirstOrDefaultAsync();
            await Task.WhenAll(allTimeTask, filterTask);

            NewsOverviewDto ParseOverview(BsonDocument doc)
            {
                int GetCount(string key) => doc.Contains(key) && doc[key].AsBsonArray.Count > 0 ? doc[key][0]["count"].AsInt32 : 0;
                return new NewsOverviewDto
                {
                    TotalNews = GetCount("totalNews"),
                    TotalNewsActive = GetCount("totalNewsActive"),
                    PendingNews = GetCount("pendingNews"),
                    ApprovedNews = GetCount("approvedNews"),
                    RejectedNews = GetCount("rejectedNews"),
                    VisibleNews = GetCount("visibleNews"),
                    HiddenNews = GetCount("hiddenNews")
                };
            }

            var overviewAllTime = ParseOverview(allTimeTask.Result);
            var overviewFilter = ParseOverview(filterTask.Result);

            return (overviewAllTime, overviewFilter);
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
            // 1. Aggregate group by eventId (string)
            var pipeline = new List<BsonDocument>
            {
                new BsonDocument("$match", new BsonDocument {
                    { "eventId", new BsonDocument("$ne", BsonNull.Value) },
                    { "createdAt", new BsonDocument {
                        { "$gte", startDate },
                        { "$lte", endDate }
                    }}
                }),
                new BsonDocument("$group", new BsonDocument {
                    { "_id", "$eventId" },
                    { "NewsCount", new BsonDocument("$sum", 1) },
                    { "ApprovedCount", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray { new BsonDocument("$eq", new BsonArray { "$isApprove", NewsStatus.Approved.ToString() }), 1, 0 })) },
                    { "LastNewsDate", new BsonDocument("$max", "$createdAt") }
                }),
                new BsonDocument("$sort", new BsonDocument("NewsCount", -1)),
                new BsonDocument("$limit", limit),
                new BsonDocument("$project", new BsonDocument {
                    { "EventId", "$_id" },
                    { "NewsCount", 1 },
                    { "ApprovedCount", 1 },
                    { "LastNewsDate", 1 },
                    { "_id", 0 }
                })
            };
            var aggResult = await _context.News.Aggregate<BsonDocument>(pipeline).ToListAsync();
            // 2. Convert EventId string to Guid, lấy thông tin Event
            var eventIdStrings = aggResult.Select(x => x["EventId"].AsString).ToList();
            var eventGuids = eventIdStrings
                .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
                .Where(g => g != Guid.Empty)
                .ToList();
            var events = await _context.Events
                .Find(Builders<Event>.Filter.In(e => e.EventId, eventGuids))
                .ToListAsync();
            var eventDict = events.ToDictionary(e => e.EventId, e => e.EventName);
            // 3. Map kết quả
            var result = aggResult.Select(x => {
                var eventIdStr = x["EventId"].AsString;
                var eventGuid = Guid.TryParse(eventIdStr, out var g) ? g : Guid.Empty;
                eventDict.TryGetValue(eventGuid, out var eventName);
                return new NewsByEventDto {
                    EventId = eventIdStr,
                    EventName = eventName ?? string.Empty,
                    NewsCount = x["NewsCount"].AsInt32,
                    ApprovedCount = x["ApprovedCount"].AsInt32,
                    LastNewsDate = x["LastNewsDate"].ToUniversalTime()
                };
            }).ToList();
            return result;
        }

        public async Task<List<NewsByAuthorDto>> GetNewsByAuthorAsync(DateTime startDate, DateTime endDate, int limit = 3)
        {
            var pipeline = new List<BsonDocument>
            {
                new BsonDocument("$match", new BsonDocument {
                    { "createdAt", new BsonDocument {
                        { "$gte", startDate },
                        { "$lte", endDate }
                    }}
                }),
                new BsonDocument("$group", new BsonDocument {
                    { "_id", "$authorId" },
                    { "TotalNews", new BsonDocument("$sum", 1) },
                    { "ApprovedNews", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray { new BsonDocument("$eq", new BsonArray { "$isApprove", NewsStatus.Approved.ToString() }), 1, 0 })) },
                    { "PendingNews", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray { new BsonDocument("$eq", new BsonArray { "$isApprove", NewsStatus.Pending.ToString() }), 1, 0 })) },
                    { "RejectedNews", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray { new BsonDocument("$eq", new BsonArray { "$isApprove", NewsStatus.Rejected.ToString() }), 1, 0 })) },
                    { "LastNewsDate", new BsonDocument("$max", "$createdAt") }
                }),
                new BsonDocument("$sort", new BsonDocument("TotalNews", -1)),
                new BsonDocument("$limit", limit),
                new BsonDocument("$lookup", new BsonDocument {
                    { "from", "Users" },
                    { "localField", "_id" }, // authorId
                    { "foreignField", "_id" }, // UserId
                    { "as", "UserInfo" }
                }),
                new BsonDocument("$unwind", new BsonDocument {
                    { "path", "$UserInfo" },
                    { "preserveNullAndEmptyArrays", true }
                }),
                new BsonDocument("$addFields", new BsonDocument {
                    { "AuthorName", "$UserInfo.fullName" },
                    { "ApprovalRate", new BsonDocument("$cond", new BsonArray {
                        new BsonDocument("$eq", new BsonArray { "$TotalNews", 0 }),
                        0,
                        new BsonDocument("$divide", new BsonArray { "$ApprovedNews", "$TotalNews" })
                    }) }
                }),
                new BsonDocument("$project", new BsonDocument {
                    { "AuthorId", "$_id" },
                    { "AuthorName", 1 },
                    { "TotalNews", 1 },
                    { "ApprovedNews", 1 },
                    { "PendingNews", 1 },
                    { "RejectedNews", 1 },
                    { "ApprovalRate", 1 },
                    { "LastNewsDate", 1 },
                    { "_id", 0 }
                })
            };
            var result = await _context.News.Aggregate<NewsByAuthorDto>(pipeline).ToListAsync();
            return result;
        }

        public async Task<List<RecentNewsDto>> GetRecentNewsAsync(DateTime startDate, DateTime endDate, int limit = 3)
        {
            var pipeline = new List<BsonDocument>
            {
                new BsonDocument("$match", new BsonDocument {
                    { "createdAt", new BsonDocument {
                        { "$gte", startDate },
                        { "$lte", endDate }
                    }}
                }),
                new BsonDocument("$sort", new BsonDocument("createdAt", -1)),
                new BsonDocument("$limit", limit),
                new BsonDocument("$lookup", new BsonDocument {
                    { "from", "Users" },
                    { "localField", "authorId" },
                    { "foreignField", "_id" },
                    { "as", "UserInfo" }
                }),
                new BsonDocument("$unwind", new BsonDocument {
                    { "path", "$UserInfo" },
                    { "preserveNullAndEmptyArrays", true }
                }),
                new BsonDocument("$project", new BsonDocument {
                    { "NewsId", "$newsId" },
                    { "NewsTitle", "$newsTitle" },
                    { "EventName", "$eventName" },
                    { "AuthorName", "$UserInfo.fullName" },
                    { "Status", "$isApprove" },
                    { "CreatedAt", "$createdAt" },
                    { "ApprovedAt", "$updatedAt" },
                    { "_id", 0 }
                })
            };
            var result = await _context.News.Aggregate<RecentNewsDto>(pipeline).ToListAsync();
            return result;
        }

        public async Task<NewsApprovalMetricsDto> GetNewsApprovalMetricsAsync(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var match = new BsonDocument {
                { "createdAt", new BsonDocument {
                    { "$gte", startDate },
                    { "$lte", endDate }
                }}
            };
            var pipeline = new List<BsonDocument>
            {
                new BsonDocument("$match", match),
                new BsonDocument("$facet", new BsonDocument
                {
                    { "totalNews", new BsonArray { new BsonDocument("$count", "count") } },
                    { "pendingApprovals", new BsonArray { new BsonDocument("$match", new BsonDocument("isApprove", NewsStatus.Pending.ToString())), new BsonDocument("$count", "count") } },
                    { "approvedNews", new BsonArray { new BsonDocument("$match", new BsonDocument("isApprove", NewsStatus.Approved.ToString())), new BsonDocument("$count", "count") } },
                    { "rejectedNews", new BsonArray { new BsonDocument("$match", new BsonDocument("isApprove", NewsStatus.Rejected.ToString())), new BsonDocument("$count", "count") } },
                    { "visibleNews", new BsonArray { new BsonDocument("$match", new BsonDocument { { "status", true }, { "isApprove", NewsStatus.Approved.ToString() } }), new BsonDocument("$count", "count") } },
                    { "hiddenNews", new BsonArray { new BsonDocument("$match", new BsonDocument { { "$or", new BsonArray { new BsonDocument("status", false), new BsonDocument("isApprove", new BsonDocument("$ne", NewsStatus.Approved.ToString())) } } }), new BsonDocument("$count", "count") } }
                })
            };
            var aggResult = await _context.News.Aggregate<BsonDocument>(pipeline).FirstOrDefaultAsync();
            int GetCount(string key) => aggResult.Contains(key) && aggResult[key].AsBsonArray.Count > 0 ? aggResult[key][0]["count"].AsInt32 : 0;
            var approvalTrend = await GenerateNewsApprovalTrend(startDate, endDate, groupBy);

            // Tối ưu: dùng aggregation pipeline để tính averageApprovalTimeHours và approvalRate
            var avgPipeline = new List<BsonDocument>
            {
                new BsonDocument("$match", new BsonDocument {
                    { "createdAt", new BsonDocument { { "$gte", startDate }, { "$lte", endDate } } },
                    { "isApprove", NewsStatus.Approved.ToString() }
                }),
                new BsonDocument("$project", new BsonDocument {
                    { "approvalTimeHours", new BsonDocument("$divide", new BsonArray {
                        new BsonDocument("$subtract", new BsonArray { "$updatedAt", "$createdAt" }),
                        1000 * 60 * 60 // milliseconds to hours
                    }) }
                }),
                new BsonDocument("$group", new BsonDocument {
                    { "_id", BsonNull.Value },
                    { "averageApprovalTimeHours", new BsonDocument("$avg", "$approvalTimeHours") },
                    { "approvedCount", new BsonDocument("$sum", 1) }
                })
            };
            var avgResult = await _context.News.Aggregate<BsonDocument>(avgPipeline).FirstOrDefaultAsync();
            double averageApprovalTimeHours = avgResult != null && avgResult.Contains("averageApprovalTimeHours") ? avgResult["averageApprovalTimeHours"].ToDouble() : 0;
            int approvedCount = avgResult != null && avgResult.Contains("approvedCount") ? avgResult["approvedCount"].ToInt32() : 0;
            // Đếm tổng số news trong filter
            var totalNews = await _context.News.CountDocumentsAsync(Builders<News>.Filter.And(
                Builders<News>.Filter.Gte(n => n.CreatedAt, startDate),
                Builders<News>.Filter.Lte(n => n.CreatedAt, endDate)
            ));
            decimal approvalRate = totalNews > 0 ? Math.Round((decimal)approvedCount / totalNews, 2) : 0;

            return new NewsApprovalMetricsDto
            {
                TotalNews = GetCount("totalNews"),
                PendingApprovals = GetCount("pendingApprovals"),
                ApprovedNews = GetCount("approvedNews"),
                RejectedNews = GetCount("rejectedNews"),
                VisibleNews = GetCount("visibleNews"),
                HiddenNews = GetCount("hiddenNews"),
                ApprovalTrend = approvalTrend,
                AverageApprovalTimeHours = averageApprovalTimeHours,
                ApprovalRate = approvalRate
            };
        }

        private async Task<List<NewsApprovalTrendDto>> GenerateNewsApprovalTrend(DateTime startDate, DateTime endDate, GroupBy groupBy)
        {
            var dateField = "$createdAt";
            var groupId = new BsonDocument();
            switch (groupBy)
            {
                case GroupBy.Day:
                    groupId = new BsonDocument {
                        { "year", new BsonDocument("$year", dateField) },
                        { "month", new BsonDocument("$month", dateField) },
                        { "day", new BsonDocument("$dayOfMonth", dateField) }
                    };
                    break;
                case GroupBy.Month:
                    groupId = new BsonDocument {
                        { "year", new BsonDocument("$year", dateField) },
                        { "month", new BsonDocument("$month", dateField) }
                    };
                    break;
                case GroupBy.Year:
                    groupId = new BsonDocument {
                        { "year", new BsonDocument("$year", dateField) }
                    };
                    break;
                case GroupBy.Week:
                    groupId = new BsonDocument {
                        { "year", new BsonDocument("$year", dateField) },
                        { "week", new BsonDocument("$isoWeek", dateField) }
                    };
                    break;
                default:
                    groupId = new BsonDocument {
                        { "year", new BsonDocument("$year", dateField) },
                        { "month", new BsonDocument("$month", dateField) },
                        { "day", new BsonDocument("$dayOfMonth", dateField) }
                    };
                    break;
            }
            var pipeline = new List<BsonDocument>
            {
                new BsonDocument("$match", new BsonDocument {
                    { "createdAt", new BsonDocument {
                        { "$gte", startDate },
                        { "$lte", endDate }
                    }}
                }),
                new BsonDocument("$group", new BsonDocument {
                    { "_id", groupId },
                    { "NewNews", new BsonDocument("$sum", 1) },
                    { "Approved", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray { new BsonDocument("$eq", new BsonArray { "$isApprove", NewsStatus.Approved.ToString() }), 1, 0 })) },
                    { "Rejected", new BsonDocument("$sum", new BsonDocument("$cond", new BsonArray { new BsonDocument("$eq", new BsonArray { "$isApprove", NewsStatus.Rejected.ToString() }), 1, 0 })) }
                }),
                new BsonDocument("$sort", new BsonDocument("_id", 1))
            };
            var trendDocs = await _context.News.Aggregate<BsonDocument>(pipeline).ToListAsync();
            var result = new List<NewsApprovalTrendDto>();
            foreach (var doc in trendDocs)
            {
                var id = doc["_id"].AsBsonDocument;
                string periodLabel = "";
                DateTime period = startDate;
                if (id.Contains("year") && id.Contains("month") && id.Contains("day"))
                {
                    int year = id["year"].AsInt32;
                    int month = id["month"].AsInt32;
                    int day = id["day"].AsInt32;
                    period = new DateTime(year, month, day);
                    periodLabel = period.ToString("yyyy-MM-dd");
                }
                else if (id.Contains("year") && id.Contains("month"))
                {
                    int year = id["year"].AsInt32;
                    int month = id["month"].AsInt32;
                    period = new DateTime(year, month, 1);
                    periodLabel = period.ToString("yyyy-MM");
                }
                else if (id.Contains("year") && id.Contains("week"))
                {
                    int year = id["year"].AsInt32;
                    int week = id["week"].AsInt32;
                    periodLabel = $"{year}-W{week:D2}";
                }
                else if (id.Contains("year"))
                {
                    int year = id["year"].AsInt32;
                    period = new DateTime(year, 1, 1);
                    periodLabel = period.ToString("yyyy");
                }
                result.Add(new NewsApprovalTrendDto
                {
                    Period = period,
                    NewNews = doc.Contains("NewNews") ? doc["NewNews"].AsInt32 : 0,
                    Approved = doc.Contains("Approved") ? doc["Approved"].AsInt32 : 0,
                    Rejected = doc.Contains("Rejected") ? doc["Rejected"].AsInt32 : 0,
                    PeriodLabel = periodLabel
                });
            }
            return result;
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
