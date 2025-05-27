using Microsoft.AspNetCore.SignalR;
using EventService.Application.Hubs;
using EventService.Application.DTOs;
using EventService.Application.Interfaces;

namespace EventService.Infrastructure.Services
{
    public class EventSignalRService : IEventSignalRService
    {
        private readonly IHubContext<EventHub> _hubContext;

        public EventSignalRService(IHubContext<EventHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task NotifyEventCreatedAsync(EventDto eventDto)
        {
            await _hubContext.Clients.Group($"Event_{eventDto.EventId}")
                .SendAsync("EventCreated", eventDto);
            
            // Notify all event managers
            await _hubContext.Clients.Group("EventManagers")
                .SendAsync("NewEventCreated", eventDto);
        }

        public async Task NotifyEventUpdatedAsync(EventDto eventDto)
        {
            await _hubContext.Clients.Group($"Event_{eventDto.EventId}")
                .SendAsync("EventUpdated", eventDto);
        }

        public async Task NotifyEventDeletedAsync(string eventId)
        {
            await _hubContext.Clients.Group($"Event_{eventId}")
                .SendAsync("EventDeleted", eventId);
        }

        public async Task NotifyEventStatusChangedAsync(string eventId, string status)
        {
            await _hubContext.Clients.Group($"Event_{eventId}")
                .SendAsync("EventStatusChanged", new { EventId = eventId, Status = status });
        }

        public async Task NotifyTicketCreatedAsync(TicketDto ticketDto)
        {
            await _hubContext.Clients.Group($"Ticket_{ticketDto.TicketId}")
                .SendAsync("TicketCreated", ticketDto);
            
            // Also notify the event group
            await _hubContext.Clients.Group($"Event_{ticketDto.EventId}")
                .SendAsync("NewTicketCreated", ticketDto);
        }

        public async Task NotifyTicketUpdatedAsync(TicketDto ticketDto)
        {
            await _hubContext.Clients.Group($"Ticket_{ticketDto.TicketId}")
                .SendAsync("TicketUpdated", ticketDto);
        }

        public async Task NotifyTicketStatusChangedAsync(string ticketId, string status)
        {
            await _hubContext.Clients.Group($"Ticket_{ticketId}")
                .SendAsync("TicketStatusChanged", new { TicketId = ticketId, Status = status });
        }

        public async Task NotifyTicketSoldAsync(string eventId, int remainingTickets)
        {
            await _hubContext.Clients.Group($"Event_{eventId}")
                .SendAsync("TicketSold", new { EventId = eventId, RemainingTickets = remainingTickets });
        }

        public async Task NotifyEventManagerAsync(string message, object data)
        {
            await _hubContext.Clients.Group("EventManagers")
                .SendAsync(message, data);
        }
    }
} 