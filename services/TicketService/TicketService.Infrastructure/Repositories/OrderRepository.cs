using Data.Mongo;
using Data.Mongo.Entities;
using MongoDB.Driver;
using SharedPref.Enums;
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

    public OrderRepository(MongoDbContext context)
    {
        _orders = context.GetCollection<TicketOrder>("TicketOrders");
        _events = context.GetCollection<Event>("Events");
        _users = context.GetCollection<User>("Users");
        _payments = context.GetCollection<Payment>("Payments");
        _discountCodes = context.GetCollection<DiscountCode>("DiscountCodes");
        _faceLogs = context.GetCollection<FaceLog>("FaceLogs");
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
} 