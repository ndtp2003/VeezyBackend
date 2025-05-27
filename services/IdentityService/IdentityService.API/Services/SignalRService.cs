using Microsoft.AspNetCore.SignalR;
using IdentityService.API.Hubs;
using IdentityService.Application.DTOs;
using IdentityService.Application.Interfaces;

namespace IdentityService.API.Services
{
    public interface ISignalRService
    {
        Task NotifyAccountUpdateAsync(string accountId, AccountResponseDto account);
        Task NotifyAccountStatusChangeAsync(string accountId, bool isOnline);
        Task NotifyAdminAsync(string message, object data);
        Task NotifyAllUsersAsync(string message, object data);
    }

    public class SignalRService : ISignalRService
    {
        private readonly IHubContext<AccountHub> _hubContext;

        public SignalRService(IHubContext<AccountHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task NotifyAccountUpdateAsync(string accountId, AccountResponseDto account)
        {
            await _hubContext.Clients.Group($"Account_{accountId}")
                .SendAsync("AccountUpdated", account);
        }

        public async Task NotifyAccountStatusChangeAsync(string accountId, bool isOnline)
        {
            await _hubContext.Clients.Group($"Account_{accountId}")
                .SendAsync("AccountStatusChanged", new { AccountId = accountId, IsOnline = isOnline });
        }

        public async Task NotifyAdminAsync(string message, object data)
        {
            await _hubContext.Clients.Group("Admins")
                .SendAsync(message, data);
        }

        public async Task NotifyAllUsersAsync(string message, object data)
        {
            await _hubContext.Clients.All
                .SendAsync(message, data);
        }
    }
} 