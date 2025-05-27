using IdentityService.Application.DTOs;

namespace IdentityService.Application.Interfaces
{
    public interface ISignalRService
    {
        Task NotifyAccountStatusChangeAsync(string accountId, bool isOnline);
        Task NotifyAccountUpdateAsync(string accountId, AccountResponseDto account);
        Task NotifyAdminAsync(string message, object data);
        Task NotifyAllUsersAsync(string message, object data);
    }
} 