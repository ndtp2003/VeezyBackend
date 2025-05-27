using Microsoft.AspNetCore.SignalR;
using EventService.Application.DTOs;

namespace EventService.Application.Hubs
{
    public class EventHub : Hub
    {
        public async Task JoinEventGroup(string eventId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Event_{eventId}");
        }

        public async Task LeaveEventGroup(string eventId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Event_{eventId}");
        }

        public async Task JoinEventManagerGroup()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "EventManagers");
        }

        public async Task LeaveEventManagerGroup()
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "EventManagers");
        }

        public async Task JoinTicketGroup(string ticketId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Ticket_{ticketId}");
        }

        public async Task LeaveTicketGroup(string ticketId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Ticket_{ticketId}");
        }
    }
} 