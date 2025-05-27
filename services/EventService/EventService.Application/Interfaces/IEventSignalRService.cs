using EventService.Application.DTOs;

namespace EventService.Application.Interfaces
{
    public interface IEventSignalRService
    {
        Task NotifyEventCreatedAsync(EventDto eventDto);
        Task NotifyEventUpdatedAsync(EventDto eventDto);
        Task NotifyEventDeletedAsync(string eventId);
        Task NotifyEventStatusChangedAsync(string eventId, string status);
        Task NotifyTicketCreatedAsync(TicketDto ticketDto);
        Task NotifyTicketUpdatedAsync(TicketDto ticketDto);
        Task NotifyTicketStatusChangedAsync(string ticketId, string status);
        Task NotifyTicketSoldAsync(string eventId, int remainingTickets);
        Task NotifyEventManagerAsync(string message, object data);
    }
} 