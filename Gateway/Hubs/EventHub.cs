using Microsoft.AspNetCore.SignalR;

namespace Gateway.Hubs
{
    public class EventHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
            }
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.User?.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{userId}");
            }
            await base.OnDisconnectedAsync(exception);
        }

        // Event related methods
        public async Task JoinEventGroup(string eventId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Event_{eventId}");
        }

        public async Task LeaveEventGroup(string eventId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Event_{eventId}");
        }

        // Event updates
        public async Task EventCreated(object eventData)
        {
            await Clients.All.SendAsync("OnEventCreated", eventData);
        }

        public async Task EventUpdated(string eventId, object eventData)
        {
            await Clients.Group($"Event_{eventId}").SendAsync("OnEventUpdated", eventData);
        }

        public async Task EventDeleted(string eventId)
        {
            await Clients.Group($"Event_{eventId}").SendAsync("OnEventDeleted", eventId);
        }

        // Ticket related methods
        public async Task TicketPurchased(string eventId, object ticketData)
        {
            await Clients.Group($"Event_{eventId}").SendAsync("OnTicketPurchased", ticketData);
        }

        public async Task TicketCancelled(string eventId, string ticketId)
        {
            await Clients.Group($"Event_{eventId}").SendAsync("OnTicketCancelled", ticketId);
        }

        public async Task TicketStatusChanged(string eventId, string ticketId, string status)
        {
            await Clients.Group($"Event_{eventId}").SendAsync("OnTicketStatusChanged", new { ticketId, status });
        }

        // Event capacity updates
        public async Task EventCapacityChanged(string eventId, int remainingCapacity)
        {
            await Clients.Group($"Event_{eventId}").SendAsync("OnEventCapacityChanged", remainingCapacity);
        }

        // Event status updates
        public async Task EventStatusChanged(string eventId, string status)
        {
            await Clients.Group($"Event_{eventId}").SendAsync("OnEventStatusChanged", new { eventId, status });
        }

        // Event participant updates
        public async Task ParticipantJoined(string eventId, object participantData)
        {
            await Clients.Group($"Event_{eventId}").SendAsync("OnParticipantJoined", participantData);
        }

        public async Task ParticipantLeft(string eventId, string participantId)
        {
            await Clients.Group($"Event_{eventId}").SendAsync("OnParticipantLeft", participantId);
        }
    }
} 