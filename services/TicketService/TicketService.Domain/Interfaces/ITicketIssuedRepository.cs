using Data.Mongo.Entities;

namespace TicketService.Domain.Interfaces;

public interface ITicketIssuedRepository
{
    Task<TicketIssued> CreateAsync(TicketIssued ticketIssued);
    Task<CheckInLog> CreateCheckInLogAsync(CheckInLog checkInLog);
    Task<List<TicketIssued>> CreateBulkAsync(List<TicketIssued> ticketIssued);
    Task<TicketIssued?> GetByIdAsync(string issuedId);
    Task<List<TicketIssued>> GetByOrderIdAsync(string orderId);
    Task<List<TicketIssued>> GetByEventIdAsync(string eventId);
    Task<TicketIssued?> GetByQrCodeAsync(string qrCode);
    Task<TicketIssued> UpdateAsync(TicketIssued ticketIssued);
    Task<bool> DeleteAsync(string issuedId);
    Task<List<TicketIssued>> GetByEmailAsync(string email);
} 