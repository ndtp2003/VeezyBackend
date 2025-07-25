using Microsoft.AspNetCore.SignalR;

namespace Gateway.Hubs
{
    public class NotificationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            // Lấy userId từ token
            var userId = Context.User?.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                // Thêm user vào group của riêng họ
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

        // Phương thức để gửi thông báo đến một user cụ thể
        public async Task SendNotificationToUser(string userId, object notification)
        {
            await Clients.Group($"User_{userId}").SendAsync("ReceiveNotification", notification);
        }

        // Phương thức để gửi thông báo đến tất cả users
        public async Task SendNotificationToAll(object notification)
        {
            await Clients.All.SendAsync("ReceiveNotification", notification);
        }

        // Phương thức để gửi thông báo đến một nhóm users
        public async Task SendNotificationToGroup(string groupName, object notification)
        {
            await Clients.Group(groupName).SendAsync("ReceiveNotification", notification);
        }

        public async Task SendNewsUpdated(object newsDto, string? groupName = null)
        {
            try
            {
                if (!string.IsNullOrEmpty(groupName))
                {
                    await Clients.Group(groupName).SendAsync("NewsUpdated", newsDto);
                }
                else
                {
                    await Clients.All.SendAsync("NewsUpdated", newsDto);
                }
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        public async Task SendQRCodeStatusChanged(object qrStatusDto, string groupName)
        {
            try
            {
                await Clients.Group(groupName).SendAsync("QRCodeStatusChanged", qrStatusDto);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }
    }
} 