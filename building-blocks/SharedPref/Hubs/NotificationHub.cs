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
}