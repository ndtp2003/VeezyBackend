using Data.Mongo.Entities;
using TicketService.Domain.Models;

namespace TicketService.Domain.Interfaces;

public interface IOrderRepository
{
    Task<TicketOrder?> GetByIdAsync(string id);
    Task<DiscountCode?> GetDiscountByCodeAsync(string code, string eventId);
    Task<DiscountCode?> GetDiscountByCodeAsync(string code); // ✅ NEW: Overload for rollback service
    Task<List<TicketOrder>> GetAllAsync(int pageNumber, int pageSize);
    Task<List<Payment>> GetAllPaymentAsync(int pageNumber, int pageSize);
    Task<PaginatedResponseModel<Payment>> GetPaymentsWithFilterAsync(PaymentFilterModel filter);
    Task<List<TicketOrder>> GetByCustomerIdAsync(string customerId, int pageNumber, int pageSize);
    Task<List<TicketOrder>> GetByEventIdAsync(string eventId, int pageNumber, int pageSize);
    Task<PaginatedResponseModel<TicketOrder>> GetOrdersWithFilterAsync(OrderFilterModel filter);
    Task<TicketOrder> CreateAsync(TicketOrder order);
    Task<TicketOrder> UpdateAsync(TicketOrder order);
    Task<DiscountCode> UpdateDiscountAsync(DiscountCode discount);
    Task<bool> DeleteAsync(string id);
    Task<long> GetTotalCountAsync();
    Task<long> GetTotalPaymentCountAsync();
    Task<long> GetTotalCountByCustomerIdAsync(string customerId);
    Task<long> GetTotalCountByEventIdAsync(string eventId);
    Task<Event?> GetEventByIdAsync(string eventId);
    Task<User?> GetUserByIdAsync(string userId);
    Task<Payment> CreatePaymentVnPayAsync(Payment payment);
    Task<Payment?> GetPaymentByOrderIdAsync(string id);
    Task<Payment?> GetPaymentByPaymentIdAsync(string id);
    Task<bool> CreateFaceLogAsync(FaceLog request);
    
    // ✅ NEW: Methods for expired orders cleanup
    Task<List<TicketOrder>> GetExpiredPendingOrdersAsync();
    Task<List<TicketOrder>> GetExpiredPendingOrdersByEventAsync(string eventId);
    Task<bool> UpdateOrderStatusAsync(string orderId, string status);

    // ✅ NEW: Bulk loading methods to prevent N+1 queries
    Task<List<User>> GetUsersByIdsAsync(List<string> userIds);
    Task<List<Event>> GetEventsByIdsAsync(List<string> eventIds);
    
    // ✅ NEW: Business validation methods
    Task<List<TicketOrder>> GetPaidOrdersByUserAndEventAsync(string userId, string eventId);
    Task<TicketOrder?> GetPaidOrderByUserAndDiscountAsync(string userId, string discountCode);
    Task<string> GetUserIdByAccountIdAsync(Guid accountId);
    Task<UserConfig?> GetUserConfigByUserIdAsync(string userId);
} 