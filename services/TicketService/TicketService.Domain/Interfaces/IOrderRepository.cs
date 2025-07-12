using Data.Mongo.Entities;
using TicketService.Domain.Models;

namespace TicketService.Domain.Interfaces;

public interface IOrderRepository
{
    Task<TicketOrder?> GetByIdAsync(string id);
    Task<DiscountCode?> GetDiscountByCodeAsync(string code, string eventId);
    Task<List<TicketOrder>> GetAllAsync(int pageNumber, int pageSize);
    Task<List<Payment>> GetAllPaymentAsync(int pageNumber, int pageSize);
    Task<List<TicketOrder>> GetByCustomerIdAsync(string customerId, int pageNumber, int pageSize);
    Task<List<TicketOrder>> GetByEventIdAsync(string eventId, int pageNumber, int pageSize);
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
} 