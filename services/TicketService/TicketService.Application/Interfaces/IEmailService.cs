using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Interfaces;
 
public interface IEmailService
{
    Task SendTicketEmailAsync(string customerEmail, string customerName, OrderResponse order, List<TicketIssuedResponse> tickets);
    Task SendWithdrawalApprovedEmailAsync(string eventManagerEmail, string eventManagerName, string eventName, decimal amount, string bankAccount, string bankAccountName, string bankName);
    Task SendWithdrawalRejectedEmailAsync(string eventManagerEmail, string eventManagerName, string eventName, decimal amount, string rejectionReason);
} 