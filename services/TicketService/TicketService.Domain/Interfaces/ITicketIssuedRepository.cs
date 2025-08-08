using Data.Mongo.Entities;
using TicketService.Domain.ExportDtos;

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
    Task<User?> GetUserByAccountIdAsync(string accountId);
    
    // NEW: Methods for check-in history
    Task<(List<TicketIssued> tickets, int totalCount)> GetCheckedInTicketsByEventAsync(string eventId, int pageNumber, int pageSize);
    Task<CheckInLog?> GetCheckInLogByTicketIssuedIdAsync(string ticketIssuedId);
    Task<User?> GetUserByIdAsync(string userId);
    Task<Account?>GetAccountByAccountIdAsync(Guid accountId);
    Task<Ticket?> GetTicketByIdAsync(string ticketId);
    Task<Event?> GetEventByIdAsync(string eventId);
    Task<List<Attendance>> GetAttendancesByAccountIdAsync(Guid accountId);
    Task<List<AttendanceExportDto>> ExportAttendancesByEventIdAsync(string eventId);
    Task<List<CheckInLogExportDto>> ExportCheckInLogsByEventIdAsync(string eventId);
    Task<List<AttendanceExportDto>> GetAttendancesByEventIdAsync(string eventId);
    Task<string?>GetCustomerAccountIdFromOrderId(string orderId);
    Task<bool> UpdateAttendanceAsync(string eventId, string accountId);
    
    // NEW: Method to update FaceLog isCheckin status
    Task<bool> UpdateFaceLogCheckinStatusAsync(string orderId, bool isCheckin);
} 