using TicketService.Application.DTOs.Responses;

namespace TicketService.Application.Interfaces;
 
public interface IEmailService
{
    Task SendTicketEmailAsync(string customerEmail, string customerName, OrderResponse order, List<TicketIssuedResponse> tickets);
} 