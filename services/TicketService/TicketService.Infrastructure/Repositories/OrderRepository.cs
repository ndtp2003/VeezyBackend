using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using MongoDB.Bson;
using SharedPref.Enums;
using TicketService.Application.Common;
using TicketService.Application.DTOs.Responses;
using TicketService.Domain.Interfaces;
using TicketService.Domain.Models;

namespace TicketService.Infrastructure.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly IMongoCollection<TicketOrder> _orders;
    private readonly IMongoCollection<Event> _events;
    private readonly IMongoCollection<User> _users;
    private readonly IMongoCollection<Payment> _payments;
    private readonly IMongoCollection<DiscountCode> _discountCodes;
    private readonly IMongoCollection<FaceLog> _faceLogs;
    private readonly IMongoCollection<Notification> _notifications;
    private readonly IMongoCollection<UserConfig> _userConfigs;

    public OrderRepository(MongoDbContext context)
    {
        _orders = context.GetCollection<TicketOrder>("TicketOrders");
        _events = context.GetCollection<Event>("Events");
        _users = context.GetCollection<User>("Users");
        _payments = context.GetCollection<Payment>("Payments");
        _discountCodes = context.GetCollection<DiscountCode>("DiscountCodes");
        _faceLogs = context.GetCollection<FaceLog>("FaceLogs");
        _notifications = context.GetCollection<Notification>("Notifications");
        _userConfigs = context.GetCollection<UserConfig>("UserConfigs");
    }

    public async Task<TicketOrder?> GetByIdAsync(string id)
    {
        return await _orders.Find(o => o.OrderId.ToString() == id).FirstOrDefaultAsync();
    }

    public async Task<DiscountCode?> GetDiscountByCodeAsync(string code, string eventId)
    {
        return await _discountCodes
            .Find(d => d.Code == code && d.EventId == eventId)
            .FirstOrDefaultAsync();
    }

    // ✅ NEW: Overload for rollback service - get discount by code only
    public async Task<DiscountCode?> GetDiscountByCodeAsync(string code)
    {
        return await _discountCodes
            .Find(d => d.Code == code)
            .FirstOrDefaultAsync();
    }

    public async Task<Payment?> GetPaymentByOrderIdAsync(string id)
    {
        return await _payments.Find(p => p.OrderId.ToString() == id).FirstOrDefaultAsync();
    }

    public async Task<Payment?> GetPaymentByPaymentIdAsync(string id)
    {
        return await _payments.Find(p => p.PaymentId.ToString() == id).FirstOrDefaultAsync();
    }

    public async Task<List<Payment>> GetAllPaymentAsync(int pageNumber, int pageSize)
    {
        return await _payments.Find(_ => true)
            .Skip((pageNumber - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();
    }

    public async Task<List<TicketOrder>> GetAllAsync(int pageNumber, int pageSize)
    {
        return await _orders.Find(_ => true)
            .Skip((pageNumber - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();
    }

    public async Task<List<TicketOrder>> GetByCustomerIdAsync(string customerId, int pageNumber, int pageSize)
    {
        return await _orders.Find(o => o.CustomerId == customerId)
            .Skip((pageNumber - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();
    }

    public async Task<List<TicketOrder>> GetByEventIdAsync(string eventId, int pageNumber, int pageSize)
    {
        return await _orders.Find(o => o.EventId.ToString() == eventId)
            .Skip((pageNumber - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();
    }

    public async Task<TicketOrder> CreateAsync(TicketOrder order)
    {
        await _orders.InsertOneAsync(order);
        return order;
    }

    public async Task<TicketOrder> UpdateAsync(TicketOrder order)
    {
        await _orders.ReplaceOneAsync(o => o.OrderId == order.OrderId, order);
        return order;
    }

    public async Task<DiscountCode> UpdateDiscountAsync(DiscountCode discount)
    {
        await _discountCodes.ReplaceOneAsync(d => d.DiscountId == discount.DiscountId, discount);
        return discount;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _orders.DeleteOneAsync(o => o.OrderId.ToString() == id);
        return result.DeletedCount > 0;
    }

    public async Task<long> GetTotalCountAsync()
    {
        return await _orders.CountDocumentsAsync(_ => true);
    }
    public async Task<long> GetTotalPaymentCountAsync()
    {
        return await _payments.CountDocumentsAsync(_ => true);
    }

    public async Task<long> GetTotalCountByCustomerIdAsync(string customerId)
    {
        return await _orders.CountDocumentsAsync(o => o.CustomerId == customerId);
    }

    public async Task<long> GetTotalCountByEventIdAsync(string eventId)
    {
        return await _orders.CountDocumentsAsync(o => o.EventId.ToString() == eventId);
    }

    public async Task<Event?> GetEventByIdAsync(string eventId)
    {
        return await _events.Find(e => e.EventId.ToString() == eventId).FirstOrDefaultAsync();
    }

    public async Task<User?> GetUserByIdAsync(string userId)
    {
        return await _users.Find(u => u.UserId.ToString() == userId).FirstOrDefaultAsync();
    }

    public async Task<Payment?> CreatePaymentVnPayAsync(Payment payment)
    {
        await _payments.InsertOneAsync(payment);
        return payment;
    }

    public async Task<bool> CreateFaceLogAsync(FaceLog request)
    {
        try
        {
            await _faceLogs.InsertOneAsync(request);
            return true;
        }
        catch (Exception ex)
        {
            return false;
        }
    }

    // ✅ NEW: Methods for expired orders cleanup
    public async Task<List<TicketOrder>> GetExpiredPendingOrdersAsync()
    {
        var now = DateTime.UtcNow;
        var filter = Builders<TicketOrder>.Filter.And(
            Builders<TicketOrder>.Filter.Eq(o => o.OrderStatus, TicketOrderStatus.Pending),
            Builders<TicketOrder>.Filter.Lt(o => o.HoldUntil, now)
        );
        
        return await _orders.Find(filter).ToListAsync();
    }

    public async Task<List<TicketOrder>> GetExpiredPendingOrdersByEventAsync(string eventId)
    {
        var now = DateTime.UtcNow;
        var filter = Builders<TicketOrder>.Filter.And(
            Builders<TicketOrder>.Filter.Eq(o => o.EventId, eventId),
            Builders<TicketOrder>.Filter.Eq(o => o.OrderStatus, TicketOrderStatus.Pending),
            Builders<TicketOrder>.Filter.Lt(o => o.HoldUntil, now)
        );
        
        return await _orders.Find(filter).ToListAsync();
    }

    public async Task<bool> UpdateOrderStatusAsync(string orderId, string status)
    {
        if (!Enum.TryParse<TicketOrderStatus>(status, out var orderStatus))
            return false;

        var filter = Builders<TicketOrder>.Filter.Eq(o => o.OrderId, orderId);
        var update = Builders<TicketOrder>.Update.Set(o => o.OrderStatus, orderStatus);
        
        var result = await _orders.UpdateOneAsync(filter, update);
        return result.ModifiedCount > 0;
    }

    // ✅ NEW: Bulk loading methods to prevent N+1 queries
    public async Task<List<User>> GetUsersByIdsAsync(List<string> userIds)
    {
        if (userIds == null || !userIds.Any())
            return new List<User>();

        // ✅ FIX: Convert string IDs to Guid before filtering
        var validUserIds = new List<Guid>();
        foreach (var userIdStr in userIds)
        {
            if (Guid.TryParse(userIdStr, out var userGuid))
            {
                validUserIds.Add(userGuid);
            }
        }

        if (!validUserIds.Any())
            return new List<User>();

        var filter = Builders<User>.Filter.In(u => u.UserId, validUserIds);
        return await _users.Find(filter).ToListAsync();
    }

    public async Task<List<Event>> GetEventsByIdsAsync(List<string> eventIds)
    {
        if (eventIds == null || !eventIds.Any())
            return new List<Event>();

        // ✅ FIX: Convert string IDs to Guid before filtering
        var validEventIds = new List<Guid>();
        foreach (var eventIdStr in eventIds)
        {
            if (Guid.TryParse(eventIdStr, out var eventGuid))
            {
                validEventIds.Add(eventGuid);
            }
        }

        if (!validEventIds.Any())
            return new List<Event>();

        var filter = Builders<Event>.Filter.In(e => e.EventId, validEventIds);
        return await _events.Find(filter).ToListAsync();
    }

    // ✅ NEW: Business validation methods
    public async Task<List<TicketOrder>> GetPaidOrdersByUserAndEventAsync(string userId, string eventId)
    {
        var filter = Builders<TicketOrder>.Filter.And(
            Builders<TicketOrder>.Filter.Eq(o => o.CustomerId, userId),
            Builders<TicketOrder>.Filter.Eq(o => o.EventId, eventId),
            Builders<TicketOrder>.Filter.Eq(o => o.OrderStatus, TicketOrderStatus.Paid)
        );
        
        return await _orders.Find(filter).ToListAsync();
    }

    public async Task<TicketOrder?> GetPaidOrderByUserAndDiscountAsync(string userId, string discountCode)
    {
        var filter = Builders<TicketOrder>.Filter.And(
            Builders<TicketOrder>.Filter.Eq(o => o.CustomerId, userId),
            Builders<TicketOrder>.Filter.Eq(o => o.DiscountCode, discountCode),
            Builders<TicketOrder>.Filter.Eq(o => o.OrderStatus, TicketOrderStatus.Paid)
        );
        
        return await _orders.Find(filter).FirstOrDefaultAsync();
    }
    public async Task<string> GetUserIdByAccountIdAsync(Guid accountId)
    {
        var user = await _users.Find(u => u.AccountId == accountId.ToString()).FirstOrDefaultAsync();
        return user?.UserId.ToString() ?? string.Empty;
    }

    // ✅ NEW: Method with filtering and search
    public async Task<PaginatedResponseModel<TicketOrder>> GetOrdersWithFilterAsync(OrderFilterModel filter)
    {
        var builder = Builders<TicketOrder>.Filter;
        var filterDefinition = builder.Empty;
        
        // Search term filter - search by OrderId, User fullName, Event eventName
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            // Use aggregation pipeline for complex search
            var pipeline = new BsonDocument[]
            {
                new BsonDocument("$lookup", new BsonDocument
                {
                    { "from", "Users" },
                    { "localField", "customerId" },
                    { "foreignField", "_id" },
                    { "as", "user" }
                }),
                new BsonDocument("$unwind", new BsonDocument
                {
                    { "path", "$user" },
                    { "preserveNullAndEmptyArrays", true }
                }),
                new BsonDocument("$lookup", new BsonDocument
                {
                    { "from", "Events" },
                    { "localField", "eventId" },
                    { "foreignField", "_id" },
                    { "as", "event" }
                }),
                new BsonDocument("$unwind", new BsonDocument
                {
                    { "path", "$event" },
                    { "preserveNullAndEmptyArrays", true }
                }),
                new BsonDocument("$addFields", new BsonDocument
                {
                    { "userName", new BsonDocument("$ifNull", new BsonArray { "$user.fullName", "" }) },
                    { "eventName", new BsonDocument("$ifNull", new BsonArray { "$event.eventName", "" }) }
                }),
                new BsonDocument("$match", new BsonDocument
                {
                    { "$or", new BsonArray
                    {
                        new BsonDocument("orderId", new BsonRegularExpression(filter.SearchTerm, "i")),
                        new BsonDocument("userName", new BsonDocument("$regex", ".*" + filter.SearchTerm + ".*").Add("$options", "i")),
                        new BsonDocument("eventName", new BsonDocument("$regex", ".*" + filter.SearchTerm + ".*").Add("$options", "i"))
                    }}
                })
            };

            // Use BsonDocument instead of TicketOrder to avoid mapping conflicts
            var searchResults = await _orders.Aggregate<BsonDocument>(pipeline).ToListAsync();
            var orderIds = searchResults.Select(doc => doc["_id"].AsString).ToList();
            
            if (orderIds.Any())
            {
                filterDefinition = builder.In(o => o.OrderId, orderIds);
            }
            else
            {
                // No search results found
                return new PaginatedResponseModel<TicketOrder>
                {
                    Items = new List<TicketOrder>(),
                    TotalItems = 0,
                    TotalPages = 0,
                    CurrentPage = filter.Page,
                    HasNextPage = false,
                    HasPreviousPage = false
                };
            }
        }
        
        // Customer ID filter
        if (!string.IsNullOrWhiteSpace(filter.CustomerId))
        {
            filterDefinition = builder.And(filterDefinition, builder.Eq(o => o.CustomerId, filter.CustomerId));
        }
        
        // Event ID filter
        if (!string.IsNullOrWhiteSpace(filter.EventId))
        {
            filterDefinition = builder.And(filterDefinition, builder.Eq(o => o.EventId, filter.EventId));
        }
        
        // Order status filter
        if (filter.OrderStatus.HasValue)
        {
            filterDefinition = builder.And(filterDefinition, builder.Eq(o => o.OrderStatus, filter.OrderStatus.Value));
        }
        
        // Amount range filter
        if (filter.MinAmount.HasValue)
        {
            filterDefinition = builder.And(filterDefinition, builder.Gte(o => o.TotalAmount, filter.MinAmount.Value));
        }
        
        if (filter.MaxAmount.HasValue)
        {
            filterDefinition = builder.And(filterDefinition, builder.Lte(o => o.TotalAmount, filter.MaxAmount.Value));
        }
        
        // Discount code filter
        if (!string.IsNullOrWhiteSpace(filter.DiscountCode))
        {
            filterDefinition = builder.And(filterDefinition, builder.Eq(o => o.DiscountCode, filter.DiscountCode));
        }
        
        // Build sort definition
        var sortDefinition = filter.SortBy?.ToLower() switch
        {
            "orderid" => filter.SortDescending ? Builders<TicketOrder>.Sort.Descending(o => o.OrderId) : Builders<TicketOrder>.Sort.Ascending(o => o.OrderId),
            "customerid" => filter.SortDescending ? Builders<TicketOrder>.Sort.Descending(o => o.CustomerId) : Builders<TicketOrder>.Sort.Ascending(o => o.CustomerId),
            "eventid" => filter.SortDescending ? Builders<TicketOrder>.Sort.Descending(o => o.EventId) : Builders<TicketOrder>.Sort.Ascending(o => o.EventId),
            "totalamount" => filter.SortDescending ? Builders<TicketOrder>.Sort.Descending(o => o.TotalAmount) : Builders<TicketOrder>.Sort.Ascending(o => o.TotalAmount),
            "orderstatus" => filter.SortDescending ? Builders<TicketOrder>.Sort.Descending(o => o.OrderStatus) : Builders<TicketOrder>.Sort.Ascending(o => o.OrderStatus),
            "holduntil" => filter.SortDescending ? Builders<TicketOrder>.Sort.Descending(o => o.HoldUntil) : Builders<TicketOrder>.Sort.Ascending(o => o.HoldUntil),
            "paidat" => filter.SortDescending ? Builders<TicketOrder>.Sort.Descending(o => o.PaidAt) : Builders<TicketOrder>.Sort.Ascending(o => o.PaidAt),
            "createdat" => filter.SortDescending ? Builders<TicketOrder>.Sort.Descending(o => o.CreatedAt) : Builders<TicketOrder>.Sort.Ascending(o => o.CreatedAt),
            _ => Builders<TicketOrder>.Sort.Combine(
                // Priority 1: Completed orders first (Paid status = enum lớn nhất)
                Builders<TicketOrder>.Sort.Descending(o => o.OrderStatus),
                // Priority 2: Then by CreatedAt (newest first)
                Builders<TicketOrder>.Sort.Descending(o => o.CreatedAt),
                // Priority 3: Then by PaidAt (newest first)
                Builders<TicketOrder>.Sort.Descending(o => o.PaidAt),
                // Priority 4: Then by TotalAmount (highest first)
                Builders<TicketOrder>.Sort.Descending(o => o.TotalAmount)
            )
        };
        
        // Execute query with pagination
        var totalItems = await _orders.CountDocumentsAsync(filterDefinition);
        var totalPages = (int)Math.Ceiling((double)totalItems / filter.PageSize);
        
        var items = await _orders.Find(filterDefinition)
            .Sort(sortDefinition)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Limit(filter.PageSize)
            .ToListAsync();
        
        return new PaginatedResponseModel<TicketOrder>
        {
            Items = items,
            TotalItems = (int)totalItems,
            TotalPages = totalPages,
            CurrentPage = filter.Page,
            HasNextPage = filter.Page < totalPages,
            HasPreviousPage = filter.Page > 1
        };
    }

    public async Task<PaginatedResponseModel<Payment>> GetPaymentsWithFilterAsync(PaymentFilterModel filter)
    {
        var builder = Builders<Payment>.Filter;
        var filterDefinition = builder.Empty;
        
        // Search term filter - search by OrderId
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            filterDefinition = builder.Regex(p => p.OrderId, new BsonRegularExpression(filter.SearchTerm, "i"));
        }
        
        // Order ID filter
        if (!string.IsNullOrWhiteSpace(filter.OrderId))
        {
            filterDefinition = builder.And(filterDefinition, builder.Eq(p => p.OrderId, filter.OrderId));
        }
        
        // Payment method filter
        if (filter.PaymentMethod.HasValue)
        {
            filterDefinition = builder.And(filterDefinition, builder.Eq(p => p.PaymentMethod, filter.PaymentMethod.Value));
        }
        
        // Payment status filter
        if (filter.PaymentStatus.HasValue)
        {
            filterDefinition = builder.And(filterDefinition, builder.Eq(p => p.PaymentStatus, filter.PaymentStatus.Value));
        }
        
        // Amount range filter
        if (filter.MinAmount.HasValue)
        {
            filterDefinition = builder.And(filterDefinition, builder.Gte(p => p.Amount, filter.MinAmount.Value));
        }
        
        if (filter.MaxAmount.HasValue)
        {
            filterDefinition = builder.And(filterDefinition, builder.Lte(p => p.Amount, filter.MaxAmount.Value));
        }
        
        // Transaction code filter
        if (!string.IsNullOrWhiteSpace(filter.TransactionCode))
        {
            filterDefinition = builder.And(filterDefinition, builder.Eq(p => p.TransactionCode, filter.TransactionCode));
        }
        
        // Build sort definition
        var sortDefinition = filter.SortBy?.ToLower() switch
        {
            "paymentid" => filter.SortDescending ? Builders<Payment>.Sort.Descending(p => p.PaymentId) : Builders<Payment>.Sort.Ascending(p => p.PaymentId),
            "orderid" => filter.SortDescending ? Builders<Payment>.Sort.Descending(p => p.OrderId) : Builders<Payment>.Sort.Ascending(p => p.OrderId),
            "amount" => filter.SortDescending ? Builders<Payment>.Sort.Descending(p => p.Amount) : Builders<Payment>.Sort.Ascending(p => p.Amount),
            "paymentmethod" => filter.SortDescending ? Builders<Payment>.Sort.Descending(p => p.PaymentMethod) : Builders<Payment>.Sort.Ascending(p => p.PaymentMethod),
            "paymentstatus" => filter.SortDescending ? Builders<Payment>.Sort.Descending(p => p.PaymentStatus) : Builders<Payment>.Sort.Ascending(p => p.PaymentStatus),
            "transactioncode" => filter.SortDescending ? Builders<Payment>.Sort.Descending(p => p.TransactionCode) : Builders<Payment>.Sort.Ascending(p => p.TransactionCode),
            "paidat" => filter.SortDescending ? Builders<Payment>.Sort.Descending(p => p.PaidAt) : Builders<Payment>.Sort.Ascending(p => p.PaidAt),
            _ => Builders<Payment>.Sort.Combine(
                // Priority 1: Successful payments first (PaymentStatus.Success = enum lớn nhất)
                Builders<Payment>.Sort.Descending(p => p.PaymentStatus),
                // Priority 2: Then by PaidAt (newest first)
                Builders<Payment>.Sort.Descending(p => p.PaidAt),
                // Priority 3: Then by Amount (highest first)
                Builders<Payment>.Sort.Descending(p => p.Amount)
            )
        };
        
        // Execute query with pagination
        var totalItems = await _payments.CountDocumentsAsync(filterDefinition);
        var totalPages = (int)Math.Ceiling((double)totalItems / filter.PageSize);
        
        var items = await _payments.Find(filterDefinition)
            .Sort(sortDefinition)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Limit(filter.PageSize)
            .ToListAsync();
        
        return new PaginatedResponseModel<Payment>
        {
            Items = items,
            TotalItems = (int)totalItems,
            TotalPages = totalPages,
            CurrentPage = filter.Page,
            HasNextPage = filter.Page < totalPages,
            HasPreviousPage = filter.Page > 1
        };
    }
    public async Task<UserConfig?> GetUserConfigByUserIdAsync(string userId)
    {
        var user = await _userConfigs.Find(u => u.UserId.ToString() == userId).FirstOrDefaultAsync();
        if (user == null) {
            user = new UserConfig
            {
                UserId = userId,
                Language = Language.Eng,
                Theme = Theme.Light,
                ReceiveEmail = true,
                ReceiveNotify = true,
                UpdatedAt = DateTime.UtcNow
            };
            await _userConfigs.InsertOneAsync(user);
        }
        return user;
    }
} 