
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using ChatService.Domain.Entities;
using ChatService.Infrastructure.Repositories;
using SharedPref.Enums;
using System.Text.Json;

namespace ChatService.Infrastructure.Services
{
    public class ChatRoomService : IChatRoomService
    {
        // UpdateRoomModeAsync: API for updating chat room mode (enum-based)
        public async Task<ChatRoomResponseDto> UpdateRoomModeAsync(string roomId, ChatRoomMode mode)
        {
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null) throw new ArgumentException("Chat room not found");
            room.Mode = mode;
            room.UpdatedAt = DateTime.UtcNow;
            var updated = await _chatRoomRepository.UpdateAsync(room);
            return await MapToResponseDto(updated);
        }

        public async Task<ChatRoomResponseDto> GetByIdAsync(string roomId)
        {
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null) throw new ArgumentException("Chat room not found");
            return await MapToResponseDto(room);
        }

        public async Task<ChatRoomResponseDto> UpdateAsync(ChatRoomResponseDto roomDto)
        {
            // Map DTO to entity (only updatable fields)
            var room = await _chatRoomRepository.GetByIdAsync(roomDto.Id);
            if (room == null) throw new ArgumentException("Chat room not found");
            // Only allow updating Mode for now (extend as needed)
            room.Mode = roomDto.Mode;
            room.UpdatedAt = DateTime.UtcNow;
            var updated = await _chatRoomRepository.UpdateAsync(room);
            return await MapToResponseDto(updated);
        }
        private readonly IChatRoomRepository _chatRoomRepository;
        private readonly IChatMessageRepository _messageRepository;
        private readonly IUserSyncService _userSyncService;

        public ChatRoomService(
            IChatRoomRepository chatRoomRepository,
            IChatMessageRepository messageRepository,
            IUserSyncService userSyncService)
        {
            _chatRoomRepository = chatRoomRepository;
            _messageRepository = messageRepository;
            _userSyncService = userSyncService;
        }

        public async Task<ChatRoomResponseDto> CreateChatRoomAsync(CreateChatRoomDto createDto)
        {
            // Ensure all participants exist in chat database
            var allUserIds = new List<string> { createDto.CreatedByUserId };
            allUserIds.AddRange(createDto.ParticipantUserIds);
            
            foreach (var userId in allUserIds.Distinct())
            {
                await _userSyncService.SyncUserAsync(userId);
            }

            var chatRoom = new ChatRoom
            {
                Id = Guid.NewGuid(),
                Name = createDto.Name,
                Description = createDto.Description,
                CreatedByUserId = createDto.CreatedByUserId,
                Type = createDto.Type,
                ParticipantIds = allUserIds.Distinct().ToList(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var createdRoom = await _chatRoomRepository.CreateAsync(chatRoom);

            // Add participants to the room
            foreach (var userId in createDto.ParticipantUserIds)
            {
                await _chatRoomRepository.AddParticipantAsync(createdRoom.Id.ToString(), userId);
            }

            return await MapToResponseDto(createdRoom);
        }

        public async Task<ChatRoomResponseDto> CreatePrivateRoomAsync(string userId1, string userId2)
        {
            // Kiểm tra đã có phòng chưa
            var existing = await _chatRoomRepository.GetPrivateChatRoomAsync(userId1, userId2);
            if (existing != null)
                return await MapToResponseDto(existing);
            // Tạo mới
            var room = new ChatRoom
            {
                Id = Guid.NewGuid(),
                Name = $"Chat {userId1} - {userId2}",
                CreatedByUserId = userId1,
                Type = ChatRoomType.Private,
                ParticipantIds = new List<string> { userId1, userId2 },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            var created = await _chatRoomRepository.CreateAsync(room);
            await _chatRoomRepository.AddParticipantAsync(created.Id.ToString(), userId1);
            await _chatRoomRepository.AddParticipantAsync(created.Id.ToString(), userId2);
            return await MapToResponseDto(created);
        }

        public async Task<ChatRoomResponseDto> CreateUserEventManagerRoomAsync(string eventId, string userId)
        {
            // Kiểm tra đã có phòng chat cho event này chưa
            var existingRoom = await _chatRoomRepository.GetByEventIdAsync(eventId);
            if (existingRoom != null)
            {
                // Nếu user chưa có trong phòng thì thêm vào
                if (!existingRoom.ParticipantIds.Contains(userId))
                {
                    await _chatRoomRepository.AddParticipantAsync(existingRoom.Id.ToString(), userId);
                }
                return await MapToResponseDto(existingRoom);
            }

            // Gọi API EventService để lấy danh sách EventManager
            var eventManagers = await GetEventManagersFromEventService(eventId);
            
            // Tạo danh sách participants bao gồm user và tất cả event managers
            var participantIds = new List<string> { userId };
            foreach (var manager in eventManagers)
            {
                // Lấy userId từ accountId của event manager
                var managerUserId = await GetUserIdFromAccountId(manager.AccountId);
                if (!string.IsNullOrEmpty(managerUserId) && !participantIds.Contains(managerUserId))
                {
                    participantIds.Add(managerUserId);
                }
            }

            // Đảm bảo tất cả participants đã được sync
            foreach (var participantId in participantIds)
            {
                await _userSyncService.SyncUserAsync(participantId);
            }

            // Tạo phòng chat mới
            var room = new ChatRoom
            {
                Id = Guid.NewGuid(),
                Name = $"Event Support Chat",
                Description = $"Support chat for event {eventId}",
                CreatedByUserId = userId,
                Type = ChatRoomType.Event,
                ParticipantIds = participantIds,
                EventId = eventId, // Thêm EventId để liên kết với event
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var created = await _chatRoomRepository.CreateAsync(room);
            
            // Thêm tất cả participants vào phòng
            foreach (var participantId in participantIds)
            {
                await _chatRoomRepository.AddParticipantAsync(created.Id.ToString(), participantId);
            }

            return await MapToResponseDto(created);
        }

        private async Task<List<EventManagerDto>> GetEventManagersFromEventService(string eventId)
        {
            try
            {
                // Validate eventId format before making HTTP call
                if (string.IsNullOrEmpty(eventId))
                {
                    Console.WriteLine($"[GetEventManagersFromEventService] EventId is null or empty");
                    return new List<EventManagerDto>();
                }

                // Handle special case for global event manager access
                if (eventId == "event-manager-global" || eventId == "global" || eventId == "all")
                {
                    Console.WriteLine($"[GetEventManagersFromEventService] Special eventId '{eventId}' detected - returning empty list (global access)");
                    return new List<EventManagerDto>();
                }

                // Validate GUID format if EventService expects GUID
                if (!Guid.TryParse(eventId, out _))
                {
                    Console.WriteLine($"[GetEventManagersFromEventService] EventId {eventId} is not a valid GUID format");
                    return new List<EventManagerDto>();
                }

                using var httpClient = new HttpClient();
                var response = await httpClient.GetAsync($"http://localhost:5004/api/Event/{eventId}/managers");
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    return System.Text.Json.JsonSerializer.Deserialize<List<EventManagerDto>>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }) ?? new List<EventManagerDto>();
                }
                Console.WriteLine($"[GetEventManagersFromEventService] API call failed with status: {response.StatusCode}");
                return new List<EventManagerDto>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching event managers: {ex.Message}");
                return new List<EventManagerDto>();
            }
        }

        private async Task<string?> GetUserIdFromAccountId(string accountId)
        {
            try
            {
                // Gọi UserSyncService để lấy user từ accountId
                var chatUser = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                return chatUser?.UserId;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting userId from accountId {accountId}: {ex.Message}");
                return null;
            }
        }

        public async Task<ChatRoomResponseDto> GetChatRoomByIdAsync(string roomId)
        {
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null) throw new ArgumentException("Chat room not found");
            return await MapToResponseDto(room);
        }

        public async Task<List<ChatRoomResponseDto>> GetUserChatRoomsAsync(string userId)
        {
            await _userSyncService.SyncUserAsync(userId);
            
            var rooms = await _chatRoomRepository.GetByUserIdAsync(userId);
            var responseRooms = new List<ChatRoomResponseDto>();

            foreach (var room in rooms)
            {
                responseRooms.Add(await MapToResponseDto(room, userId));
            }

            return responseRooms;
        }

        public async Task<ChatRoomResponseDto> UpdateChatRoomAsync(string roomId, UpdateChatRoomDto updateDto, string userId)
        {
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null)
                throw new ArgumentException("Chat room not found");

            if (room.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Only room creator can update the room");

            if (!string.IsNullOrEmpty(updateDto.Name))
                room.Name = updateDto.Name;

            if (updateDto.Description != null)
                room.Description = updateDto.Description;

            room.UpdatedAt = DateTime.UtcNow;

            var updatedRoom = await _chatRoomRepository.UpdateAsync(room);
            return await MapToResponseDto(updatedRoom);
        }

        public async Task<bool> DeleteChatRoomAsync(string roomId, string userId)
        {
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null)
                return false;

            if (room.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Only room creator can delete the room");

            return await _chatRoomRepository.DeleteAsync(roomId);
        }

        public async Task<bool> AddParticipantAsync(string roomId, string userId, string addedByUserId)
        {
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null)
                return false;

            if (room.CreatedByUserId != addedByUserId)
                throw new UnauthorizedAccessException("Only room creator can add participants");

            await _userSyncService.SyncUserAsync(userId);
            return await _chatRoomRepository.AddParticipantAsync(roomId, userId);
        }

        public async Task<bool> RemoveParticipantAsync(string roomId, string userId, string removedByUserId)
        {
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null)
                return false;

            if (room.CreatedByUserId != removedByUserId)
                throw new UnauthorizedAccessException("Only room creator can remove participants");

            // Nếu user là co-leader thì loại khỏi danh sách co-leader
            if (room.CoLeaderIds.Contains(userId))
            {
                room.CoLeaderIds.Remove(userId);
                await _chatRoomRepository.UpdateAsync(room);
            }

            return await _chatRoomRepository.RemoveParticipantAsync(roomId, userId);
        }

        public async Task<bool> LeaveChatRoomAsync(string roomId, string userId)
        {
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null)
                return false;

            if (room.CreatedByUserId == userId)
                throw new InvalidOperationException("Room creator cannot leave the room. Transfer ownership or delete the room instead.");

            return await _chatRoomRepository.RemoveParticipantAsync(roomId, userId);
        }

        public async Task<List<ChatParticipantDto>> GetRoomParticipantsAsync(string roomId)
        {
            var participants = await _chatRoomRepository.GetRoomParticipantsAsync(roomId);
            var participantDtos = new List<ChatParticipantDto>();
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null) return participantDtos;

            foreach (var participant in participants)
            {
                var chatUser = await _userSyncService.GetChatUserAsync(participant.UserId);
                if (chatUser != null)
                {
                    string role = "member";
                    if (participant.UserId == room.CreatedByUserId)
                        role = "owner";
                    else if (room.CoLeaderIds.Contains(participant.UserId))
                        role = "co-leader";
                    participantDtos.Add(new ChatParticipantDto
                    {
                        UserId = participant.UserId,
                        UserName = chatUser.UserName,
                        AvatarUrl = chatUser.AvatarUrl,
                        JoinedAt = participant.JoinedAt,
                        IsOnline = false, // TODO: Implement online status tracking
                        Role = role
                    });
                }
            }

            return participantDtos;
        }

        public async Task<ChatRoomResponseDto?> GetPrivateChatRoomAsync(string userId1, string userId2)
        {
            await _userSyncService.SyncUserAsync(userId1);
            await _userSyncService.SyncUserAsync(userId2);

            var room = await _chatRoomRepository.GetPrivateChatRoomAsync(userId1, userId2);
            return room != null ? await MapToResponseDto(room) : null;
        }

        public async Task<bool> MarkRoomAsReadAsync(string roomId, string userId)
        {
            return await _messageRepository.MarkRoomMessagesAsReadAsync(roomId, userId);
        }

        public async Task<int> GetUnreadCountAsync(string roomId, string userId)
        {
            return await _messageRepository.GetUnreadCountAsync(roomId, userId);
        }

        public async Task<string?> GetUserIdByAccountIdAsync(string accountId)
        {
            // Truy vấn userId từ accountId trong chat DB
            var user = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
            return user?.UserId;
        }

        public async Task<string?> GetAnyAdminUserIdAsync()
        {
            // Lấy tất cả user có Role == "Admin" trong chat DB, lấy userId đầu tiên
            var admins = await _userSyncService.GetAllAdminsAsync();
            return admins.FirstOrDefault()?.UserId;
        }

        public async Task<ChatRoomResponseDto> CreatePrivateRoomWithAllAdminsAsync(string userId)
        {
            // Lấy tất cả admin hiện tại
            var admins = await _userSyncService.GetAllAdminsAsync();
            var adminIds = admins.Select(a => a.UserId).Distinct().ToList();
            var participantIds = new List<string> { userId };
            participantIds.AddRange(adminIds);
            participantIds = participantIds.Distinct().ToList();

            // Kiểm tra đã có phòng chưa (phòng private với đúng các participant này)
            var allRooms = await _chatRoomRepository.GetByUserIdAsync(userId);
            foreach (var room in allRooms)
            {
                if (room.Type == ChatRoomType.Private &&
                    room.ParticipantIds.Count == participantIds.Count &&
                    !participantIds.Except(room.ParticipantIds).Any())
                {
                    return await MapToResponseDto(room);
                }
            }

            // Tạo mới
            var chatRoom = new ChatRoom
            {
                Id = Guid.NewGuid(),
                Name = "Chat with admin",
                CreatedByUserId = userId,
                Type = ChatRoomType.Private,
                ParticipantIds = participantIds,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            var createdRoom = await _chatRoomRepository.CreateAsync(chatRoom);
            foreach (var pid in participantIds)
            {
                await _chatRoomRepository.AddParticipantAsync(createdRoom.Id.ToString(), pid);
            }
            return await MapToResponseDto(createdRoom);
        }

        public async Task<List<ChatRoomWithUserRoleDto>> GetAllUserAdminChatRoomsAsync()
        {
            // Lấy tất cả admin
            var admins = await _userSyncService.GetAllAdminsAsync();
            var adminIds = admins.Select(a => a.UserId).ToHashSet();
            // Lấy tất cả phòng private
            var allRooms = await _chatRoomRepository.GetAllPrivateRoomsAsync();
            var result = new List<ChatRoomWithUserRoleDto>();
            foreach (var room in allRooms)
            {
                // Chỉ lấy phòng có ít nhất 1 admin và 1 user thường
                var hasAdmin = room.ParticipantIds.Any(id => adminIds.Contains(id));
                var hasUser = room.ParticipantIds.Any(id => !adminIds.Contains(id));
                if (hasAdmin && hasUser)
                {
                    var participants = new List<ChatParticipantWithRoleDto>();
                    foreach (var userId in room.ParticipantIds)
                    {
                        var user = await _userSyncService.GetChatUserAsync(userId);
                        if (user == null) continue;
                        string role = adminIds.Contains(userId) ? "admin" : "user";
                        if (userId == room.CreatedByUserId) role = "owner";
                        participants.Add(new ChatParticipantWithRoleDto
                        {
                            UserId = userId,
                            UserName = user.UserName,
                            AvatarUrl = user.AvatarUrl,
                            Role = role
                        });
                    }
                    result.Add(new ChatRoomWithUserRoleDto
                    {
                        RoomId = room.Id.ToString(),
                        RoomName = room.Name,
                        Description = room.Description,
                        CreatedAt = room.CreatedAt,
                        UpdatedAt = room.UpdatedAt,
                        Participants = participants,
                        Mode = room.Mode
                    });
                }
            }
            return result;
        }

        public async Task<List<ChatRoomWithUserRoleDto>> GetEventManagerChatRoomsAsync(string accountId)
        {
            try
            {
                // Get Event Manager UserId from AccountId
                var eventManager = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (eventManager == null)
                {
                    return new List<ChatRoomWithUserRoleDto>();
                }

                // Get all admins for role identification
                var admins = await _userSyncService.GetAllAdminsAsync();
                var adminIds = admins.Select(a => a.UserId).ToHashSet();

                // Get all rooms where this event manager is a participant
                var allRooms = await _chatRoomRepository.GetByUserIdAsync(eventManager.UserId);
                var result = new List<ChatRoomWithUserRoleDto>();

                foreach (var room in allRooms)
                {
                    var participants = new List<ChatParticipantWithRoleDto>();
                    
                    foreach (var userId in room.ParticipantIds)
                    {
                        var user = await _userSyncService.GetChatUserAsync(userId);
                        if (user == null) continue;

                        string role = "user";
                        if (adminIds.Contains(userId))
                        {
                            role = "admin";
                        }
                        else if (user.Role == "EventManager")
                        {
                            role = "eventmanager";
                        }
                        
                        if (userId == room.CreatedByUserId) 
                        {
                            role = "owner";
                        }

                        participants.Add(new ChatParticipantWithRoleDto
                        {
                            UserId = userId,
                            UserName = user.UserName,
                            AvatarUrl = user.AvatarUrl,
                            Role = role
                        });
                    }

                    result.Add(new ChatRoomWithUserRoleDto
                    {
                        RoomId = room.Id.ToString(),
                        RoomName = room.Name,
                        Description = room.Description,
                        CreatedAt = room.CreatedAt,
                        UpdatedAt = room.UpdatedAt,
                        Participants = participants
                    });
                }

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[EventManagerChatRooms] Error: {ex.Message}");
                return new List<ChatRoomWithUserRoleDto>();
            }
        }

        public async Task<ChatRoomResponseDto?> GetEventChatRoomAsync(string eventId, string accountId)
        {
            try
            {
                Console.WriteLine($"[GetEventChatRoom] Starting - EventId: '{eventId}', AccountId: '{accountId}'");
                
                // Validate eventId format
                if (string.IsNullOrEmpty(eventId))
                {
                    Console.WriteLine($"[GetEventChatRoom] EventId is null or empty");
                    throw new ArgumentException("EventId cannot be null or empty");
                }

                // Get the chat room for this event
                var eventRoom = await _chatRoomRepository.GetByEventIdAsync(eventId);
                if (eventRoom == null)
                {
                    Console.WriteLine($"[GetEventChatRoom] No chat room found for event {eventId}");
                    return null;
                }

                Console.WriteLine($"[GetEventChatRoom] Found event room: {eventRoom.Id}, Name: {eventRoom.Name}");

                // Get user from accountId
                var user = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (user == null)
                {
                    Console.WriteLine($"[GetEventChatRoom] User not found for accountId: {accountId}");
                    throw new UnauthorizedAccessException("User not found");
                }

                Console.WriteLine($"[GetEventChatRoom] Found user: {user.UserId}, Role: {user.Role}");

                // Check if user is admin
                var admins = await _userSyncService.GetAllAdminsAsync();
                var isAdmin = admins.Any(a => a.UserId == user.UserId);
                
                if (isAdmin)
                {
                    Console.WriteLine($"[GetEventChatRoom] User {user.UserId} is admin - access granted");
                    // Admin can access any event chat room
                    return await MapToResponseDto(eventRoom, user.UserId);
                }

                // Check if user is event manager for this event
                var eventManagers = await GetEventManagersFromEventService(eventId);
                Console.WriteLine($"[GetEventChatRoom] Found {eventManagers.Count} event managers for event {eventId}");
                
                var isEventManager = eventManagers.Any(em => em.AccountId == accountId);
                
                if (!isEventManager)
                {
                    Console.WriteLine($"[GetEventChatRoom] User {accountId} is not an event manager for event {eventId} - access denied");
                    throw new UnauthorizedAccessException($"You are not authorized to access this event's chat room. You must be an event manager for event {eventId} or an admin.");
                }

                Console.WriteLine($"[GetEventChatRoom] User {accountId} is event manager for event {eventId} - access granted");

                // User is event manager, check if they are participant in the room
                if (!eventRoom.ParticipantIds.Contains(user.UserId))
                {
                    Console.WriteLine($"[GetEventChatRoom] Adding event manager {user.UserId} to room {eventRoom.Id}");
                    // Add event manager to the room if not already a participant
                    await _chatRoomRepository.AddParticipantAsync(eventRoom.Id.ToString(), user.UserId);
                    eventRoom.ParticipantIds.Add(user.UserId);
                }

                return await MapToResponseDto(eventRoom, user.UserId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetEventChatRoom] Error: {ex.Message}");
                throw;
            }
        }

        public async Task<List<ChatRoomResponseDto>> GetEventChatRoomsAsync(string eventId, string accountId)
        {
            try
            {
                Console.WriteLine($"[GetEventChatRooms] Starting - EventId: '{eventId}', AccountId: '{accountId}'");
                
                // Validate eventId format
                if (string.IsNullOrEmpty(eventId))
                {
                    Console.WriteLine($"[GetEventChatRooms] EventId is null or empty");
                    throw new ArgumentException("EventId cannot be null or empty");
                }

                // Handle special case for global event manager access
                if (eventId == "event-manager-global" || eventId == "global" || eventId == "all")
                {
                    Console.WriteLine($"[GetEventChatRooms] Special eventId '{eventId}' detected - returning all event manager chat rooms");
                    
                    // Get all event manager chat rooms and convert to ChatRoomResponseDto
                    var allEventManagerRooms = await GetEventManagerChatRoomsAsync(accountId);
                    return allEventManagerRooms.Select(room => new ChatRoomResponseDto
                    {
                        Id = room.RoomId,
                        Name = room.RoomName,
                        Description = room.Description,
                        CreatedByUserId = room.Participants.FirstOrDefault(p => p.Role.Contains("owner") || p.Role.Contains("admin"))?.UserId ?? "",
                        CreatedByUserName = room.Participants.FirstOrDefault(p => p.Role.Contains("owner") || p.Role.Contains("admin"))?.UserName ?? "",
                        Type = ChatRoomType.Event, // Use enum value
                        CreatedAt = room.CreatedAt,
                        UpdatedAt = room.UpdatedAt,
                        Participants = room.Participants.Select(p => new ChatParticipantDto
                        {
                            UserId = p.UserId,
                            UserName = p.UserName,
                            AvatarUrl = p.AvatarUrl // Use correct property name
                        }).ToList(),
                        LastMessage = null, // EventManagerChatRooms không có LastMessage
                        UnreadCount = 0,    // EventManagerChatRooms không có UnreadCount
                        CoLeaderIds = new List<string>(), // Default empty list
                        LastMessageId = null,
                        EventId = "event-manager-global" // Special event ID for global access
                    }).ToList();
                }

                // Validate GUID format for real event IDs
                if (!Guid.TryParse(eventId, out _))
                {
                    Console.WriteLine($"[GetEventChatRooms] EventId {eventId} is not a valid GUID format");
                    throw new ArgumentException($"Invalid eventId format: {eventId}. Expected GUID format.");
                }

                // Get user from accountId
                var user = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (user == null)
                {
                    Console.WriteLine($"[GetEventChatRooms] User not found for accountId: {accountId}");
                    throw new UnauthorizedAccessException("User not found");
                }

                Console.WriteLine($"[GetEventChatRooms] Found user: {user.UserId}, Role: {user.Role}");

                // Check if user is admin
                var admins = await _userSyncService.GetAllAdminsAsync();
                var isAdmin = admins.Any(a => a.UserId == user.UserId);
                
                if (!isAdmin)
                {
                    // Check if user is event manager for this event
                    var eventManagers = await GetEventManagersFromEventService(eventId);
                    Console.WriteLine($"[GetEventChatRooms] Found {eventManagers.Count} event managers for event {eventId}");
                    
                    var isEventManager = eventManagers.Any(em => em.AccountId == accountId);
                    
                    if (!isEventManager)
                    {
                        Console.WriteLine($"[GetEventChatRooms] User {accountId} is not an event manager for event {eventId} - access denied");
                        throw new UnauthorizedAccessException($"You are not authorized to access this event's chat rooms. You must be an event manager for event {eventId} or an admin.");
                    }
                }

                Console.WriteLine($"[GetEventChatRooms] User {accountId} has access - fetching chat rooms");

                // Get all chat rooms for this event
                var eventRooms = await _chatRoomRepository.GetAllByEventIdAsync(eventId);
                Console.WriteLine($"[GetEventChatRooms] Found {eventRooms.Count} chat rooms for event {eventId}");

                // Convert to response DTOs
                var result = new List<ChatRoomResponseDto>();
                foreach (var room in eventRooms)
                {
                    // For event managers, add them to room if not already participant
                    if (!isAdmin && !room.ParticipantIds.Contains(user.UserId))
                    {
                        Console.WriteLine($"[GetEventChatRooms] Adding event manager {user.UserId} to room {room.Id}");
                        await _chatRoomRepository.AddParticipantAsync(room.Id.ToString(), user.UserId);
                        room.ParticipantIds.Add(user.UserId);
                    }

                    var roomDto = await MapToResponseDto(room, user.UserId);
                    result.Add(roomDto);
                }

                Console.WriteLine($"[GetEventChatRooms] Successfully mapped {result.Count} chat rooms");
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetEventChatRooms] Error: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> CanAccessEventChatRoomAsync(string eventId, string accountId)
        {
            try
            {
                // Get user from accountId
                var user = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (user == null)
                {
                    return false;
                }

                // Check if user is admin
                var admins = await _userSyncService.GetAllAdminsAsync();
                var isAdmin = admins.Any(a => a.UserId == user.UserId);
                
                if (isAdmin)
                {
                    return true;
                }

                // Check if user is event manager for this event
                var eventManagers = await GetEventManagersFromEventService(eventId);
                var isEventManager = eventManagers.Any(em => em.AccountId == accountId);
                
                return isEventManager;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CanAccessEventChatRoom] Error: {ex.Message}");
                return false;
            }
        }

        private async Task<ChatRoomResponseDto> MapToResponseDto(ChatRoom room, string? currentUserId = null)
        {
            var participants = await GetRoomParticipantsAsync(room.Id.ToString());
            var lastMessage = room.LastMessageId.HasValue ? await _messageRepository.GetByIdAsync(room.LastMessageId.Value.ToString()) : null;
            
            // Calculate unread count for current user if provided, otherwise use room creator
            var userIdForUnreadCount = currentUserId ?? room.CreatedByUserId;
            var unreadCount = await GetUnreadCountAsync(room.Id.ToString(), userIdForUnreadCount);

            var createdByUser = await _userSyncService.GetChatUserAsync(room.CreatedByUserId);

            return new ChatRoomResponseDto
            {
                Id = room.Id.ToString(),
                Name = room.Name,
                Description = room.Description,
                CreatedByUserId = room.CreatedByUserId,
                CreatedByUserName = createdByUser?.UserName ?? "Unknown User",
                Type = room.Type,
                CreatedAt = room.CreatedAt,
                UpdatedAt = room.UpdatedAt,
                Participants = participants,
                LastMessage = lastMessage != null ? MapToMessageDto(lastMessage) : null,
                UnreadCount = unreadCount,
                CoLeaderIds = room.CoLeaderIds,
                LastMessageId = room.LastMessageId?.ToString(),
                EventId = room.EventId // Thêm EventId
            };
        }

        private ChatMessageDto MapToMessageDto(ChatMessage message)
        {
            return new ChatMessageDto
            {
                Id = message.Id.ToString(),
                RoomId = message.RoomId.ToString(),
                SenderUserId = message.SenderUserId,
                Content = message.Content,
                Type = message.Type,
                Attachments = message.Attachments.Select(a => new MessageAttachmentDto
                {
                    Id = a.Id,
                    FileName = a.FileName,
                    FileUrl = a.FileUrl,
                    FileType = a.FileType,
                    FileSize = a.FileSize
                }).ToList(),
                ReplyToMessageId = message.ReplyToMessageId?.ToString(),
                CreatedAt = message.CreatedAt,
                UpdatedAt = message.UpdatedAt,
                IsEdited = message.IsEdited,
                IsDeleted = message.IsDeleted,
                ReadByUserIds = message.ReadByUserIds
            };
        }

        public async Task<List<ChatRoomResponseDto>> GetAllChatRoomsAsync(string? currentUserId = null)
        {
            var chatRooms = await _chatRoomRepository.GetAllAsync();
            var result = new List<ChatRoomResponseDto>();

            foreach (var room in chatRooms)
            {
                result.Add(await MapToResponseDto(room, currentUserId));
            }

            return result;
        }

        public async Task<int> GetTotalRoomsCountAsync()
        {
            return await _chatRoomRepository.GetTotalCountAsync();
        }

        public async Task<int> GetActiveRoomsCountAsync()
        {
            return await _chatRoomRepository.GetActiveCountAsync();
        }

        // AI Chat Integration Methods
        public async Task<ChatRoomResponseDto> CreateOrGetAIChatRoomAsync(string userId)
        {
            // Kiểm tra đã có AI room cho user này chưa
            var userRooms = await _chatRoomRepository.GetByUserIdAsync(userId);
            var existingAIRoom = userRooms.FirstOrDefault(r => r.Type == ChatRoomType.AISupport && r.IsAIRoom);
            
            if (existingAIRoom != null)
            {
                return await MapToResponseDto(existingAIRoom);
            }

            // Đảm bảo user được sync
            await _userSyncService.SyncUserAsync(userId);

            // Tạo AI chatroom mới
            var aiRoom = new ChatRoom
            {
                Id = Guid.NewGuid(),
                Name = "AI Assistant Chat",
                Description = "Chat with AI Assistant for event support and information",
                CreatedByUserId = userId,
                Type = ChatRoomType.AISupport,
                IsAIRoom = true,
                ParticipantIds = new List<string> { userId },
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var createdAIRoom = await _chatRoomRepository.CreateAsync(aiRoom);
            await _chatRoomRepository.AddParticipantAsync(createdAIRoom.Id.ToString(), userId);

            // Tự động tạo admin room song song
            var adminRoom = await CreateLinkedAdminRoomAsync(createdAIRoom.Id.ToString(), userId);
            
            // Link AI room với admin room
            createdAIRoom.LinkedAdminRoomId = adminRoom.Id;
            await _chatRoomRepository.UpdateAsync(createdAIRoom);

            return await MapToResponseDto(createdAIRoom);
        }

        public async Task<ChatRoomResponseDto> TransferAIToAdminAsync(string aiRoomId, string userId)
        {
            var aiRoom = await _chatRoomRepository.GetByIdAsync(aiRoomId);
            if (aiRoom == null || !aiRoom.IsAIRoom)
                throw new ArgumentException("AI room not found");

            if (aiRoom.CreatedByUserId != userId)
                throw new UnauthorizedAccessException("Only room creator can transfer to admin");

            // Đánh dấu đã transfer
            aiRoom.IsTransferredToAdmin = true;
            aiRoom.TransferredToAdminAt = DateTime.UtcNow;
            await _chatRoomRepository.UpdateAsync(aiRoom);

            // Lấy hoặc tạo admin room
            var adminRoom = await GetOrCreateLinkedAdminRoomAsync(aiRoomId, userId);
            
            return adminRoom;
        }

        public async Task<ChatRoomResponseDto?> GetLinkedAdminRoomAsync(string aiRoomId)
        {
            var aiRoom = await _chatRoomRepository.GetByIdAsync(aiRoomId);
            if (aiRoom?.LinkedAdminRoomId == null)
                return null;

            var adminRoom = await _chatRoomRepository.GetByIdAsync(aiRoom.LinkedAdminRoomId);
            return adminRoom != null ? await MapToResponseDto(adminRoom) : null;
        }

        public async Task<bool> SyncMessageToAdminRoomAsync(string aiRoomId, string messageContent, string senderUserId, bool isAIResponse = false)
        {
            try
            {
                var aiRoom = await _chatRoomRepository.GetByIdAsync(aiRoomId);
                if (aiRoom?.LinkedAdminRoomId == null)
                    return false;

                // Tạo message trong admin room
                var adminMessage = new ChatMessage
                {
                    Id = Guid.NewGuid().ToString(),
                    RoomId = aiRoom.LinkedAdminRoomId,
                    SenderUserId = senderUserId,
                    Content = isAIResponse ? $"[AI]: {messageContent}" : messageContent,
                    Type = MessageType.Text,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _messageRepository.CreateAsync(adminMessage);
                
                // Update admin room's last message
                var adminRoom = await _chatRoomRepository.GetByIdAsync(aiRoom.LinkedAdminRoomId);
                if (adminRoom != null)
                {
                    adminRoom.LastMessageId = Guid.Parse(adminMessage.Id);
                    adminRoom.LastMessageAt = DateTime.UtcNow;
                    adminRoom.UpdatedAt = DateTime.UtcNow;
                    await _chatRoomRepository.UpdateAsync(adminRoom);
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error syncing message to admin room: {ex.Message}");
                return false;
            }
        }

        // Helper methods for AI integration
        private async Task<ChatRoomResponseDto> CreateLinkedAdminRoomAsync(string aiRoomId, string userId)
        {
            // Lấy tất cả admin
            var admins = await _userSyncService.GetAllAdminsAsync();
            var adminIds = admins.Select(a => a.UserId).Distinct().ToList();
            var participantIds = new List<string> { userId };
            participantIds.AddRange(adminIds);
            participantIds = participantIds.Distinct().ToList();

            // Đảm bảo tất cả participants được sync
            foreach (var participantId in participantIds)
            {
                await _userSyncService.SyncUserAsync(participantId);
            }

            // Tạo admin room
            var adminRoom = new ChatRoom
            {
                Id = Guid.NewGuid(),
                Name = "Admin Support Chat",
                Description = $"Admin support room linked to AI chat {aiRoomId}",
                CreatedByUserId = userId,
                Type = ChatRoomType.Private,
                ParticipantIds = participantIds,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var createdAdminRoom = await _chatRoomRepository.CreateAsync(adminRoom);
            
            // Thêm tất cả participants vào room
            foreach (var participantId in participantIds)
            {
                await _chatRoomRepository.AddParticipantAsync(createdAdminRoom.Id.ToString(), participantId);
            }

            return await MapToResponseDto(createdAdminRoom);
        }

        private async Task<ChatRoomResponseDto> GetOrCreateLinkedAdminRoomAsync(string aiRoomId, string userId)
        {
            var existingAdminRoom = await GetLinkedAdminRoomAsync(aiRoomId);
            if (existingAdminRoom != null)
                return existingAdminRoom;

            return await CreateLinkedAdminRoomAsync(aiRoomId, userId);
        }
    }

    // DTO for EventManager
    public class EventManagerDto
    {
        public string AccountId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}