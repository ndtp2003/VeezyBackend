using ChatService.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace ChatService.Infrastructure.Services
{
    public class EventManagerChatSyncService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<EventManagerChatSyncService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(5); // Check every 5 minutes

        public EventManagerChatSyncService(
            IServiceProvider serviceProvider,
            ILogger<EventManagerChatSyncService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("EventManagerChatSyncService is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SyncEventManagersToExistingChatsAsync();
                    await Task.Delay(_checkInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("EventManagerChatSyncService is stopping.");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred while syncing event managers to chats.");
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); // Retry after 1 minute
                }
            }
        }

        private async Task SyncEventManagersToExistingChatsAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var chatRoomService = scope.ServiceProvider.GetRequiredService<IChatRoomService>();
            var userSyncService = scope.ServiceProvider.GetRequiredService<IUserSyncService>();

            _logger.LogInformation("Starting event manager chat sync...");

            try
            {
                // Lấy tất cả chat rooms loại Event
                var allChatRooms = await chatRoomService.GetAllChatRoomsAsync();
                var eventChatRooms = allChatRooms.Where(r => r.Type.ToString() == "Event").ToList();

                foreach (var chatRoom in eventChatRooms)
                {
                    if (string.IsNullOrEmpty(chatRoom.EventId))
                        continue;

                    try
                    {
                        // Lấy danh sách event managers hiện tại từ EventService
                        var currentEventManagers = await GetEventManagersFromEventService(chatRoom.EventId);
                        
                        // Lấy danh sách participants hiện tại trong chat room
                        var currentParticipants = chatRoom.Participants?.Select(p => p.UserId).ToList() ?? new List<string>();

                        // Tìm event managers chưa có trong chat room
                        foreach (var manager in currentEventManagers)
                        {
                            var managerUserId = await GetUserIdFromAccountId(manager.AccountId, userSyncService);
                            if (!string.IsNullOrEmpty(managerUserId) && !currentParticipants.Contains(managerUserId))
                            {
                                // Thêm event manager vào chat room
                                await chatRoomService.AddParticipantAsync(chatRoom.Id, managerUserId, chatRoom.CreatedByUserId);
                                _logger.LogInformation("Added new event manager {ManagerId} to chat room {RoomId} for event {EventId}", 
                                    managerUserId, chatRoom.Id, chatRoom.EventId);

                                // Gửi SignalR notification
                                try
                                {
                                    var notificationService = scope.ServiceProvider.GetService<IChatNotificationService>();
                                    if (notificationService != null)
                                    {
                                        // Thông báo cho event manager mới về việc được thêm vào room
                                        await notificationService.NotifyUserJoinedRoom(managerUserId, new
                                        {
                                            RoomId = chatRoom.Id,
                                            RoomName = chatRoom.Name,
                                            RoomType = chatRoom.Type.ToString(),
                                            EventId = chatRoom.EventId,
                                            AddedAt = DateTime.UtcNow,
                                            Reason = "AutoAddedAsEventManager"
                                        });

                                        // Thông báo cho tất cả participants trong room về member mới
                                        await notificationService.NotifyParticipantAdded(chatRoom.Id, new
                                        {
                                            RoomId = chatRoom.Id,
                                            UserId = managerUserId,
                                            UserName = manager.UserName,
                                            AddedAt = DateTime.UtcNow,
                                            AddedBy = "System",
                                            Reason = "EventManagerAutoSync"
                                        });

                                        _logger.LogInformation("Sent SignalR notifications for new event manager {ManagerId} in room {RoomId}", 
                                            managerUserId, chatRoom.Id);
                                    }
                                }
                                catch (Exception signalREx)
                                {
                                    _logger.LogError(signalREx, "Error sending SignalR notification for new event manager {ManagerId}", managerUserId);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error syncing event managers for chat room {RoomId}", chatRoom.Id);
                    }
                }

                _logger.LogInformation("Event manager chat sync completed.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during event manager chat sync.");
            }
        }

        private async Task<List<EventManagerDto>> GetEventManagersFromEventService(string eventId)
        {
            try
            {
                // Handle special case for global event manager access
                if (eventId == "event-manager-global" || eventId == "global" || eventId == "all")
                {
                    _logger.LogInformation("Special eventId '{EventId}' detected in sync - skipping EventService call", eventId);
                    return new List<EventManagerDto>();
                }

                // Validate GUID format
                if (!Guid.TryParse(eventId, out _))
                {
                    _logger.LogWarning("EventId '{EventId}' is not a valid GUID format - skipping EventService call", eventId);
                    return new List<EventManagerDto>();
                }

                using var httpClient = new HttpClient();
                var eventServiceUrl = Environment.GetEnvironmentVariable("EVENT_SERVICE_URL") ?? "http://eventservice:5004";
                var response = await httpClient.GetAsync($"{eventServiceUrl}/api/Event/{eventId}/managers");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return JsonSerializer.Deserialize<List<EventManagerDto>>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }) ?? new List<EventManagerDto>();
                }
                return new List<EventManagerDto>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching event managers for event {EventId}", eventId);
                return new List<EventManagerDto>();
            }
        }

        private async Task<string?> GetUserIdFromAccountId(string accountId, IUserSyncService userSyncService)
        {
            try
            {
                var chatUser = await userSyncService.GetChatUserByAccountIdAsync(accountId);
                return chatUser?.UserId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting userId from accountId {AccountId}", accountId);
                return null;
            }
        }
    }
}
