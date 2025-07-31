using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace SharedPref.Hubs;

public class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirst("sub")?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, userId);
            await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
        }

        // Auto-join admin to Admins group if they are admin
        var roleStr = Context.User?.FindFirst(ClaimTypes.Role)?.Value ?? 
                     Context.User?.FindFirst("role")?.Value ?? 
                     Context.User?.FindFirst("roles")?.Value;
        
        bool isAdmin = false;
        if (int.TryParse(roleStr, out int role) && role == 0)
        {
            isAdmin = true;
        }
        else if (string.Equals(roleStr, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            isAdmin = true;
        }
        
        if (isAdmin)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
            Console.WriteLine($"[NotificationHub] Admin user {userId} auto-joined Admins group on connect");
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirst("sub")?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, userId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{userId}");
        }

        // Remove admin from Admins group if they are admin
        var roleStr = Context.User?.FindFirst(ClaimTypes.Role)?.Value ?? 
                     Context.User?.FindFirst("role")?.Value ?? 
                     Context.User?.FindFirst("roles")?.Value;
        
        bool isAdmin = false;
        if (int.TryParse(roleStr, out int role) && role == 0)
        {
            isAdmin = true;
        }
        else if (string.Equals(roleStr, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            isAdmin = true;
        }
        
        if (isAdmin)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Admins");
            Console.WriteLine($"[NotificationHub] Admin user {userId} removed from Admins group on disconnect");
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinAdminGroup()
    {
        // Try multiple claim types for role
        var roleStr = Context.User?.FindFirst(ClaimTypes.Role)?.Value ?? 
                     Context.User?.FindFirst("role")?.Value ?? 
                     Context.User?.FindFirst("roles")?.Value;
        
        Console.WriteLine($"[NotificationHub] JoinAdminGroup called");
        Console.WriteLine($"[NotificationHub] Role claim: {roleStr}");
        Console.WriteLine($"[NotificationHub] All claims: {string.Join(", ", Context.User?.Claims?.Select(c => $"{c.Type}={c.Value}") ?? new string[0])}");
        
        // Check if user is admin (role = 0 or role = "Admin")
        bool isAdmin = false;
        if (int.TryParse(roleStr, out int role) && role == 0)
        {
            isAdmin = true;
        }
        else if (string.Equals(roleStr, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            isAdmin = true;
        }
        
        if (isAdmin)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
            Console.WriteLine($"User {Context.User?.FindFirst("sub")?.Value} joined Admins group");
        }
        else
        {
            Console.WriteLine($"User {Context.User?.FindFirst("sub")?.Value} is not admin (role: {roleStr}), cannot join Admins group");
        }
    }

    public async Task LeaveAdminGroup()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Admins");
    }

    public async Task JoinGroup(string groupName)
    {
        try
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
            Console.WriteLine($"[NotificationHub] ConnectionId {Context.ConnectionId} joined group {groupName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NotificationHub] Error joining group {groupName}: {ex.Message}");
            throw;
        }
    }

    public async Task LeaveGroup(string groupName)
    {
        try
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
            Console.WriteLine($"[NotificationHub] ConnectionId {Context.ConnectionId} left group {groupName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NotificationHub] Error leaving group {groupName}: {ex.Message}");
            throw;
        }
    }

    public async Task JoinUserGroup(string userId)
    {
        try
        {
            if (string.IsNullOrEmpty(userId) || !Guid.TryParse(userId, out _))
            {
                throw new ArgumentException("Invalid userId format");
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
            Console.WriteLine($"[NotificationHub] ConnectionId {Context.ConnectionId} joined User_{userId} group");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NotificationHub] Error joining User_{userId} group: {ex.Message}");
            throw;
        }
    }

    public async Task LeaveUserGroup(string userId)
    {
        try
        {
            if (string.IsNullOrEmpty(userId) || !Guid.TryParse(userId, out _))
            {
                throw new ArgumentException("Invalid userId format");
            }

            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{userId}");
            Console.WriteLine($"[NotificationHub] ConnectionId {Context.ConnectionId} left User_{userId} group");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[NotificationHub] Error leaving User_{userId} group: {ex.Message}");
            throw;
        }
    }
}