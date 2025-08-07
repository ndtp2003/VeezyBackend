using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using ChatService.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ChatService.Infrastructure.Services
{
    public class NotificationService : INotificationService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<NotificationService> _logger;
        private readonly string _notificationServiceUrl;

        public NotificationService(
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<NotificationService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _notificationServiceUrl = configuration["NotificationService:BaseUrl"] ?? "http://localhost:5003";
        }

        public async Task<bool> SendChatMessageNotificationAsync(
            IEnumerable<string> userIds,
            string chatRoomId,
            string senderId,
            string senderName,
            string messagePreview,
            string? redirectUrl = null)
        {
            try
            {
                var payload = new
                {
                    userIds = userIds,
                    chatRoomId = chatRoomId,
                    senderId = senderId,
                    senderName = senderName,
                    messagePreview = messagePreview,
                    redirectUrl = redirectUrl ?? $"/chat/{chatRoomId}"
                };

                var jsonContent = JsonSerializer.Serialize(payload);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                _logger.LogInformation("Sending chat message notification to {UserCount} users", ((List<string>)userIds).Count);

                var response = await _httpClient.PostAsync($"{_notificationServiceUrl}/api/notification/chat-message", content);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Successfully sent chat message notification");
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning("Failed to send chat message notification. Status: {Status}, Error: {Error}", 
                        response.StatusCode, errorContent);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending chat message notification");
                return false;
            }
        }
    }
}
