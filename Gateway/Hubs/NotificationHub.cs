using Microsoft.AspNetCore.SignalR;

namespace Gateway.Hubs
{
    public class NotificationHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            // Lấy userId từ token
            var userId = Context.User?.FindFirst("sub")?.Value;
            Console.WriteLine($"[NotificationHub] User connecting: userId={userId}");
            
            if (!string.IsNullOrEmpty(userId))
            {
                // Thêm user vào group của riêng họ
                await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
                Console.WriteLine($"[NotificationHub] Added user {userId} to group User_{userId}");
                
                // Kiểm tra role để thêm vào admin group nếu cần
                var role = Context.User?.FindFirst("role")?.Value ?? 
                          Context.User?.FindFirst("http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value;
                
                Console.WriteLine($"[NotificationHub] User {userId} has role: {role}");
                
                if (role == "0" || role == "Admin") // Admin role
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
                    Console.WriteLine($"[NotificationHub] Added user {userId} to Admins group");
                }
            }
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.User?.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{userId}");
                
                // Remove from admin group if admin
                var role = Context.User?.FindFirst("role")?.Value ?? 
                          Context.User?.FindFirst("http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value;
                
                if (role == "0" || role == "Admin")
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Admins");
                }
            }
            await base.OnDisconnectedAsync(exception);
        }

        // Admin group methods
        public async Task JoinAdminGroup()
        {
            var role = Context.User?.FindFirst("role")?.Value ?? 
                      Context.User?.FindFirst("http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value;
            
            if (role == "0" || role == "Admin")
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
            }
        }

        public async Task LeaveAdminGroup()
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Admins");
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

        // Fund/Payment related notifications
        public async Task SendFundUpdated(object fundDto, string? groupName = null)
        {
            try
            {
                if (!string.IsNullOrEmpty(groupName))
                {
                    await Clients.Group(groupName).SendAsync("FundUpdated", fundDto);
                }
                else
                {
                    await Clients.All.SendAsync("FundUpdated", fundDto);
                }
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        public async Task SendPaymentStatusChanged(object paymentDto, string userId)
        {
            try
            {
                await Clients.Group($"User_{userId}").SendAsync("PaymentStatusChanged", paymentDto);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // Event related notifications
        public async Task SendEventStatusChanged(object eventDto, string? groupName = null)
        {
            try
            {
                if (!string.IsNullOrEmpty(groupName))
                {
                    await Clients.Group(groupName).SendAsync("EventStatusChanged", eventDto);
                }
                else
                {
                    await Clients.All.SendAsync("EventStatusChanged", eventDto);
                }
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        public async Task SendEventApprovalStatusChanged(object eventDto)
        {
            try
            {
                // Gửi đến Admins
                await Clients.Group("Admins").SendAsync("EventApprovalStatusChanged", eventDto);
                
                // Gửi đến Event Manager của event đó
                var eventManagerId = eventDto.GetType().GetProperty("CreatedBy")?.GetValue(eventDto)?.ToString();
                if (!string.IsNullOrEmpty(eventManagerId))
                {
                    await Clients.Group($"User_{eventManagerId}").SendAsync("EventApprovalStatusChanged", eventDto);
                }
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // User activity notifications
        public async Task SendUserOnlineStatusChanged(string userId, bool isOnline)
        {
            try
            {
                await Clients.All.SendAsync("UserOnlineStatusChanged", new { userId, isOnline, timestamp = DateTime.UtcNow });
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // Report related notifications
        public async Task SendReportStatusChanged(object reportDto)
        {
            try
            {
                // Gửi đến Admins
                await Clients.Group("Admins").SendAsync("ReportStatusChanged", reportDto);
                
                // Gửi đến user tạo report
                var reporterId = reportDto.GetType().GetProperty("ReporterId")?.GetValue(reportDto)?.ToString();
                if (!string.IsNullOrEmpty(reporterId))
                {
                    await Clients.Group($"User_{reporterId}").SendAsync("ReportStatusChanged", reportDto);
                }
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // Analytics notifications
        public async Task SendAnalyticsUpdated(object analyticsDto, string? targetUserId = null)
        {
            try
            {
                if (!string.IsNullOrEmpty(targetUserId))
                {
                    await Clients.Group($"User_{targetUserId}").SendAsync("AnalyticsUpdated", analyticsDto);
                }
                else
                {
                    await Clients.Group("Admins").SendAsync("AnalyticsUpdated", analyticsDto);
                }
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // System-wide notifications
        public async Task SendSystemMaintenanceNotification(object maintenanceDto)
        {
            try
            {
                await Clients.All.SendAsync("SystemMaintenanceNotification", maintenanceDto);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // Ticket/Order notifications
        public async Task SendTicketStatusChanged(object ticketDto, string userId)
        {
            try
            {
                await Clients.Group($"User_{userId}").SendAsync("TicketStatusChanged", ticketDto);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        public async Task SendOrderStatusChanged(object orderDto, string userId)
        {
            try
            {
                await Clients.Group($"User_{userId}").SendAsync("OrderStatusChanged", orderDto);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // Face recognition notifications
        public async Task SendFaceRecognitionResult(object faceResultDto, string userId)
        {
            try
            {
                await Clients.Group($"User_{userId}").SendAsync("FaceRecognitionResult", faceResultDto);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // Follow/Unfollow notifications
        public async Task SendFollowStatusChanged(object followDto, string targetUserId)
        {
            try
            {
                await Clients.Group($"User_{targetUserId}").SendAsync("FollowStatusChanged", followDto);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // Feedback notifications
        public async Task SendFeedbackStatusChanged(object feedbackDto)
        {
            try
            {
                await Clients.Group("Admins").SendAsync("FeedbackStatusChanged", feedbackDto);
                
                // Gửi đến user tạo feedback
                var feedbackUserId = feedbackDto.GetType().GetProperty("UserId")?.GetValue(feedbackDto)?.ToString();
                if (!string.IsNullOrEmpty(feedbackUserId))
                {
                    await Clients.Group($"User_{feedbackUserId}").SendAsync("FeedbackStatusChanged", feedbackDto);
                }
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // Admin-specific notifications
        public async Task SendAdminTaskNotification(object taskDto)
        {
            try
            {
                await Clients.Group("Admins").SendAsync("AdminTaskNotification", taskDto);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        // Notification read/unread status
        public async Task SendNotificationRead(string notificationId, string userId)
        {
            try
            {
                await Clients.Group($"User_{userId}").SendAsync("NotificationRead", notificationId);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        public async Task SendAllNotificationsRead(string userId)
        {
            try
            {
                await Clients.Group($"User_{userId}").SendAsync("AllNotificationsRead");
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }

        public async Task SendNotificationsDeleted(string userId, string? redirectUrlPattern = null)
        {
            try
            {
                await Clients.Group($"User_{userId}").SendAsync("NotificationsDeleted", redirectUrlPattern);
            }
            catch (Exception ex)
            {
                // Logging lỗi nếu cần
            }
        }
    }
} 