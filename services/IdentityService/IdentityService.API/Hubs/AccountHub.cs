using Microsoft.AspNetCore.SignalR;
using IdentityService.Application.DTOs;

namespace IdentityService.API.Hubs
{
    public class AccountHub : Hub
    {
        public async Task JoinAccountGroup(string accountId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Account_{accountId}");
        }

        public async Task LeaveAccountGroup(string accountId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Account_{accountId}");
        }

        public async Task JoinAdminGroup()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
        }

        public async Task LeaveAdminGroup()
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Admins");
        }
    }
} 