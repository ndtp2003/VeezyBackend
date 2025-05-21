using Data.Mongo.Entities;

namespace TicketService.Domain.Interfaces;

public interface IOrderRepository
{
    Task<TicketOrder?> GetByIdAsync(string id);
    Task<List<TicketOrder>> GetAllAsync(int pageNumber, int pageSize);
    Task<List<TicketOrder>> GetByCustomerIdAsync(string customerId, int pageNumber, int pageSize);
    Task<TicketOrder> CreateAsync(TicketOrder order);
    Task<TicketOrder> UpdateAsync(TicketOrder order);
    Task<bool> DeleteAsync(string id);
    Task<long> GetTotalCountAsync();
    Task<long> GetTotalCountByCustomerIdAsync(string customerId);
} 