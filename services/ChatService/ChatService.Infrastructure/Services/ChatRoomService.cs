
using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using ChatService.Domain.Entities;
using ChatService.Infrastructure.Repositories;
using SharedPref.Enums;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace ChatService.Infrastructure.Services
{
    public class ChatRoomService : IChatRoomService
    {
        // UpdateRoomModeAsync: API for updating chat room mode (enum-based)
        public async Task<ChatRoomResponseDto> UpdateRoomModeAsync(string roomId, ChatRoomMode mode)
        {
            Console.WriteLine($"[ChatRoomService] UpdateRoomModeAsync called: roomId={roomId}, mode={mode}");
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null) 
            {
                Console.WriteLine($"[ChatRoomService] Chat room not found: {roomId}");
                throw new ArgumentException("Chat room not found");
            }
            Console.WriteLine($"[ChatRoomService] Found room: {room.Id}, current mode: {room.Mode}");
            
            // Check if mode is actually changing to avoid unnecessary updates
            if (room.Mode == mode)
            {
                Console.WriteLine($"[ChatRoomService] Room mode is already {mode}, skipping update");
                return await MapToResponseDto(room);
            }
            
            room.Mode = mode;
            room.UpdatedAt = DateTime.UtcNow;
            var updated = await _chatRoomRepository.UpdateAsync(room);
            Console.WriteLine($"[ChatRoomService] Room updated successfully: {updated.Id}, new mode: {updated.Mode}");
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
        private readonly IConfiguration _configuration;
        private static readonly SemaphoreSlim _createAdminRoomSemaphore = new SemaphoreSlim(1, 1); // Mutex for admin room creation

        public ChatRoomService(
            IChatRoomRepository chatRoomRepository,
            IChatMessageRepository messageRepository,
            IUserSyncService userSyncService,
            IConfiguration configuration)
        {
            _chatRoomRepository = chatRoomRepository;
            _messageRepository = messageRepository;
            _userSyncService = userSyncService;
            _configuration = configuration;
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
                Console.WriteLine($"[GetEventManagersFromEventService] Starting - EventId: '{eventId}'");
                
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

                // Build base URL from configuration/env with sensible fallbacks
                var baseUrl = _configuration["EventService:BaseUrl"]
                              ?? _configuration["Gateway:BaseUrl"]
                              ?? Environment.GetEnvironmentVariable("EVENT_SERVICE_BASE_URL")
                              ?? "http://localhost:5004";

                if (baseUrl.EndsWith("/")) baseUrl = baseUrl.TrimEnd('/');
                
                var apiUrl = $"{baseUrl}/api/Event/{eventId}/managers";
                Console.WriteLine($"[GetEventManagersFromEventService] Calling EventService API: {apiUrl}");

                using var httpClient = new HttpClient();
                var response = await httpClient.GetAsync(apiUrl);
                Console.WriteLine($"[GetEventManagersFromEventService] EventService response status: {response.StatusCode}");
                
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"[GetEventManagersFromEventService] EventService response content: {json}");
                    
                    var eventManagers = System.Text.Json.JsonSerializer.Deserialize<List<EventManagerDto>>(json, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    }) ?? new List<EventManagerDto>();
                    
                    Console.WriteLine($"[GetEventManagersFromEventService] Deserialized {eventManagers.Count} event managers");
                    return eventManagers;
                }
                
                Console.WriteLine($"[GetEventManagersFromEventService] API call failed with status: {response.StatusCode}");
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"[GetEventManagersFromEventService] Error response content: {errorContent}");
                return new List<EventManagerDto>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetEventManagersFromEventService] Error fetching event managers: {ex.Message}");
                Console.WriteLine($"[GetEventManagersFromEventService] Stack trace: {ex.StackTrace}");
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
            try
            {
                var participants = await _chatRoomRepository.GetRoomParticipantsAsync(roomId);
                var participantDtos = new List<ChatParticipantDto>();
                var room = await _chatRoomRepository.GetByIdAsync(roomId);
                if (room == null) 
                {
                    Console.WriteLine($"[GetRoomParticipantsAsync] Room not found for roomId: {roomId}");
                    return participantDtos;
                }

                if (participants == null)
                {
                    Console.WriteLine($"[GetRoomParticipantsAsync] No participants found for roomId: {roomId}");
                    return participantDtos;
                }

                foreach (var participant in participants)
                {
                    try
                    {
                        if (participant == null) continue;
                        
                        var chatUser = await _userSyncService.GetChatUserAsync(participant.UserId);
                        if (chatUser != null)
                        {
                            string role = "member";
                            if (participant.UserId == room.CreatedByUserId)
                                role = "owner";
                            else if (room.CoLeaderIds != null && room.CoLeaderIds.Contains(participant.UserId))
                                role = "co-leader";
                            
                            participantDtos.Add(new ChatParticipantDto
                            {
                                UserId = participant.UserId,
                                UserName = chatUser.UserName ?? string.Empty,
                                AvatarUrl = chatUser.AvatarUrl ?? string.Empty,
                                JoinedAt = participant.JoinedAt,
                                IsOnline = false, // TODO: Implement online status tracking
                                Role = role
                            });
                        }
                        else
                        {
                            Console.WriteLine($"[GetRoomParticipantsAsync] Chat user not found for userId: {participant.UserId}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[GetRoomParticipantsAsync] Error processing participant {participant?.UserId}: {ex.Message}");
                        continue;
                    }
                }

                Console.WriteLine($"[GetRoomParticipantsAsync] Successfully processed {participantDtos.Count} participants for room {roomId}");
                return participantDtos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetRoomParticipantsAsync] Error getting participants for room {roomId}: {ex.Message}");
                return new List<ChatParticipantDto>();
            }
        }

        public async Task<bool> IsUserInRoomAsync(string roomId, string userId)
        {
            return await _chatRoomRepository.IsUserInRoomAsync(roomId, userId);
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
            try
            {
                if (string.IsNullOrEmpty(roomId) || string.IsNullOrEmpty(userId))
                {
                    Console.WriteLine($"[GetUnreadCountAsync] Invalid parameters - roomId: {roomId}, userId: {userId}");
                    return 0;
                }
                
                var count = await _messageRepository.GetUnreadCountAsync(roomId, userId);
                Console.WriteLine($"[GetUnreadCountAsync] Unread count for room {roomId}, user {userId}: {count}");
                return count;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetUnreadCountAsync] Error getting unread count for room {roomId}, user {userId}: {ex.Message}");
                return 0;
            }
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
            Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Starting for userId: {userId}");
            
            // Use semaphore to prevent race condition when multiple requests create admin room simultaneously
            await _createAdminRoomSemaphore.WaitAsync();
            try
            {
                Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Acquired mutex lock for userId: {userId}");
                
                // Lấy tất cả admin hiện tại
                var admins = await _userSyncService.GetAllAdminsAsync();
                var adminIds = admins.Select(a => a.UserId).Distinct().ToList();
                var participantIds = new List<string> { userId };
                participantIds.AddRange(adminIds);
                participantIds = participantIds.Distinct().ToList();
                
                Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Participants: [{string.Join(", ", participantIds)}]");

                // Kiểm tra đã có phòng chưa (phòng private với đúng các participant này)
                var allRooms = await _chatRoomRepository.GetByUserIdAsync(userId);
                Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Found {allRooms.Count} existing rooms for user");
                
                foreach (var room in allRooms)
                {
                    Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Checking room {room.Id}: Type={room.Type}, ParticipantCount={room.ParticipantIds.Count}, Participants=[{string.Join(", ", room.ParticipantIds)}]");
                    
                    if (room.Type == ChatRoomType.Private &&
                        room.ParticipantIds.Count == participantIds.Count &&
                        !participantIds.Except(room.ParticipantIds).Any())
                    {
                        Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Found existing room {room.Id}, returning it");
                        return await MapToResponseDto(room);
                    }
                }

                Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] No existing room found, creating new one");
                
                // Tạo mới
                var chatRoom = new ChatRoom
                {
                    Id = Guid.NewGuid(),
                    Name = "Chat with admin",
                    CreatedByUserId = userId,
                    Type = ChatRoomType.Private,
                    ParticipantIds = participantIds,
                    Mode = SharedPref.Enums.ChatRoomMode.AI, // Explicitly set default mode to AI
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                
                Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Creating new room with ID: {chatRoom.Id}");
                var createdRoom = await _chatRoomRepository.CreateAsync(chatRoom);
                Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Room created successfully: {createdRoom.Id}");
                
                foreach (var pid in participantIds)
                {
                    await _chatRoomRepository.AddParticipantAsync(createdRoom.Id.ToString(), pid);
                    Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Added participant {pid} to room {createdRoom.Id}");
                }
                
                var result = await MapToResponseDto(createdRoom);
                Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Returning room DTO: {result.Id}");
                return result;
            }
            finally
            {
                Console.WriteLine($"[CreatePrivateRoomWithAllAdminsAsync] Releasing mutex lock for userId: {userId}");
                _createAdminRoomSemaphore.Release();
            }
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
                    var roomDto = new ChatRoomWithUserRoleDto
                    {
                        RoomId = room.Id.ToString(),
                        RoomName = room.Name,
                        Description = room.Description,
                        CreatedAt = room.CreatedAt,
                        UpdatedAt = room.UpdatedAt,
                        Participants = participants,
                        Mode = room.Mode
                    };
                    
                    // Debug logging
                    Console.WriteLine($"[DEBUG] Room ID: {room.Id}, RoomId String: {room.Id.ToString()}, Name: {room.Name}");
                    Console.WriteLine($"[DEBUG] DTO RoomId: {roomDto.RoomId}, RoomName: {roomDto.RoomName}");
                    
                    result.Add(roomDto);
                }
            }
            return result;
        }

        public async Task<List<ChatRoomWithUserRoleDto>> GetEventManagerChatRoomsAsync(string accountId)
        {
            try
            {
                Console.WriteLine($"[GetEventManagerChatRoomsAsync] Starting for accountId: {accountId}");
                
                // Get Event Manager UserId from AccountId
                var eventManager = await _userSyncService.GetChatUserByAccountIdAsync(accountId);
                if (eventManager == null)
                {
                    Console.WriteLine($"[GetEventManagerChatRoomsAsync] Event manager not found for accountId: {accountId}");
                    return new List<ChatRoomWithUserRoleDto>();
                }

                Console.WriteLine($"[GetEventManagerChatRoomsAsync] Found event manager: {eventManager.UserId}, Role: {eventManager.Role}");

                // Get all admins for role identification
                var admins = await _userSyncService.GetAllAdminsAsync();
                var adminIds = admins.Select(a => a.UserId).ToHashSet();
                Console.WriteLine($"[GetEventManagerChatRoomsAsync] Found {adminIds.Count} admins");

                // Get all rooms where this event manager is a participant
                var allRooms = await _chatRoomRepository.GetByUserIdAsync(eventManager.UserId);
                Console.WriteLine($"[GetEventManagerChatRoomsAsync] Found {allRooms.Count} rooms for user {eventManager.UserId}");
                
                var result = new List<ChatRoomWithUserRoleDto>();

                foreach (var room in allRooms)
                {
                    try
                    {
                        Console.WriteLine($"[GetEventManagerChatRoomsAsync] Processing room {room.Id}: {room.Name}, Type: {room.Type}");
                        
                        var participants = new List<ChatParticipantWithRoleDto>();
                        
                        if (room.ParticipantIds != null)
                        {
                            foreach (var userId in room.ParticipantIds)
                            {
                                try
                                {
                                    var user = await _userSyncService.GetChatUserAsync(userId);
                                    if (user == null) 
                                    {
                                        Console.WriteLine($"[GetEventManagerChatRoomsAsync] User not found for userId: {userId}");
                                        continue;
                                    }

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
                                        UserName = user.UserName ?? string.Empty,
                                        AvatarUrl = user.AvatarUrl ?? string.Empty,
                                        Role = role
                                    });
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"[GetEventManagerChatRoomsAsync] Error processing participant {userId}: {ex.Message}");
                                    continue;
                                }
                            }
                        }

                        result.Add(new ChatRoomWithUserRoleDto
                        {
                            RoomId = room.Id.ToString(),
                            RoomName = room.Name ?? string.Empty,
                            Description = room.Description ?? string.Empty,
                            CreatedAt = room.CreatedAt,
                            UpdatedAt = room.UpdatedAt,
                            Participants = participants,
                            Mode = room.Mode
                        });
                        
                        Console.WriteLine($"[GetEventManagerChatRoomsAsync] Successfully processed room {room.Id} with {participants.Count} participants");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[GetEventManagerChatRoomsAsync] Error processing room {room.Id}: {ex.Message}");
                        continue;
                    }
                }

                Console.WriteLine($"[GetEventManagerChatRoomsAsync] Successfully processed {result.Count} rooms");
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetEventManagerChatRoomsAsync] Error: {ex.Message}");
                Console.WriteLine($"[GetEventManagerChatRoomsAsync] Stack trace: {ex.StackTrace}");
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
                    
                    try
                    {
                        // Get all event manager chat rooms and convert to ChatRoomResponseDto
                        var allEventManagerRooms = await GetEventManagerChatRoomsAsync(accountId);
                        Console.WriteLine($"[GetEventChatRooms] Found {allEventManagerRooms.Count} event manager rooms for global access");
                        
                        var managerRooms = allEventManagerRooms.Select(room => new ChatRoomResponseDto
                        {
                            Id = room.RoomId,
                            Name = room.RoomName ?? string.Empty,
                            Description = room.Description ?? string.Empty,
                            CreatedByUserId = room.Participants?.FirstOrDefault(p => p.Role.Contains("owner") || p.Role.Contains("admin"))?.UserId ?? "",
                            CreatedByUserName = room.Participants?.FirstOrDefault(p => p.Role.Contains("admin"))?.UserName ?? "",
                            Type = ChatRoomType.Event, // Use enum value
                            CreatedAt = room.CreatedAt,
                            UpdatedAt = room.UpdatedAt,
                            Participants = room.Participants?.Select(p => new ChatParticipantDto
                            {
                                UserId = p.UserId,
                                UserName = p.UserName ?? string.Empty,
                                AvatarUrl = p.AvatarUrl ?? string.Empty // Use correct property name
                            }).ToList() ?? new List<ChatParticipantDto>(),
                            LastMessage = null, // EventManagerChatRooms không có LastMessage
                            UnreadCount = 0,    // EventManagerChatRooms không có UnreadCount
                            CoLeaderIds = new List<string>(), // Default empty list
                            LastMessageId = null,
                            EventId = "event-manager-global", // Special event ID for global access
                            Mode = room.Mode // Add Mode property
                        }).ToList();
                        
                        Console.WriteLine($"[GetEventChatRooms] Successfully converted {managerRooms.Count()} event manager rooms to response DTOs");
                        return managerRooms.ToList();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[GetEventChatRooms] Error in global event manager rooms conversion: {ex.Message}");
                        Console.WriteLine($"[GetEventChatRooms] Stack trace: {ex.StackTrace}");
                        // Return empty list instead of throwing to prevent 500 error
                        return new List<ChatRoomResponseDto>();
                    }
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
                Console.WriteLine($"[GetEventChatRooms] User is admin: {isAdmin}");
                
                if (!isAdmin)
                {
                    // Check if user is event manager for this event
                    Console.WriteLine($"[GetEventChatRooms] Checking if user {accountId} is event manager for event {eventId}");
                    var eventManagers = await GetEventManagersFromEventService(eventId);
                    Console.WriteLine($"[GetEventChatRooms] Found {eventManagers.Count} event managers for event {eventId}");
                    Console.WriteLine($"[GetEventChatRooms] Event managers: {string.Join(", ", eventManagers.Select(em => $"{em.AccountId}:{em.UserName}"))}");
                    
                    var isEventManager = eventManagers.Any(em => em.AccountId == accountId);
                    Console.WriteLine($"[GetEventChatRooms] User {accountId} is event manager for event {eventId}: {isEventManager}");
                    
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
                
                if (eventRooms.Count == 0)
                {
                    Console.WriteLine($"[GetEventChatRooms] No chat rooms found for event {eventId} - returning empty list");
                    return new List<ChatRoomResponseDto>();
                }

                // Convert to response DTOs
                var result = new List<ChatRoomResponseDto>();
                foreach (var room in eventRooms)
                {
                    try
                    {
                        Console.WriteLine($"[GetEventChatRooms] Processing room {room.Id}: {room.Name}, EventId: {room.EventId}, Participants: {string.Join(", ", room.ParticipantIds ?? new List<string>())}");
                        
                        // For event managers, add them to room if not already participant
                        if (!isAdmin && room.ParticipantIds != null && !room.ParticipantIds.Contains(user.UserId))
                        {
                            Console.WriteLine($"[GetEventChatRooms] Adding event manager {user.UserId} to room {room.Id}");
                            await _chatRoomRepository.AddParticipantAsync(room.Id.ToString(), user.UserId);
                            room.ParticipantIds.Add(user.UserId);
                        }

                        var roomDto = await MapToResponseDto(room, user.UserId);
                        result.Add(roomDto);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[GetEventChatRooms] Error processing room {room.Id}: {ex.Message}");
                        // Continue with other rooms instead of failing completely
                        continue;
                    }
                }

                Console.WriteLine($"[GetEventChatRooms] Successfully mapped {result.Count} chat rooms");
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetEventChatRooms] Error: {ex.Message}");
                Console.WriteLine($"[GetEventChatRooms] Stack trace: {ex.StackTrace}");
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
            try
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
                    Name = room.Name ?? string.Empty,
                    Description = room.Description ?? string.Empty,
                    CreatedByUserId = room.CreatedByUserId ?? string.Empty,
                    CreatedByUserName = createdByUser?.UserName ?? "Unknown User",
                    Type = room.Type,
                    CreatedAt = room.CreatedAt,
                    UpdatedAt = room.UpdatedAt,
                    Participants = participants ?? new List<ChatParticipantDto>(),
                    LastMessage = lastMessage != null ? MapToMessageDto(lastMessage) : null,
                    LastMessageAt = room.LastMessageAt, // Thêm LastMessageAt để sắp xếp
                    UnreadCount = unreadCount,
                    CoLeaderIds = room.CoLeaderIds ?? new List<string>(),
                    LastMessageId = room.LastMessageId?.ToString(),
                    EventId = room.EventId ?? string.Empty, // Thêm EventId
                    Mode = room.Mode // Thêm Mode
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MapToResponseDto] Error mapping room {room.Id}: {ex.Message}");
                throw;
            }
        }

        private ChatMessageDto MapToMessageDto(ChatMessage message)
        {
            try
            {
                if (message == null)
                {
                    Console.WriteLine("[MapToMessageDto] Message is null");
                    return new ChatMessageDto();
                }

                return new ChatMessageDto
                {
                    Id = message.Id.ToString(),
                    RoomId = message.RoomId.ToString(),
                    SenderUserId = message.SenderUserId ?? string.Empty,
                    Content = message.Content ?? string.Empty,
                    Type = message.Type,
                    Attachments = message.Attachments?.Select(a => new MessageAttachmentDto
                    {
                        Id = a.Id ?? string.Empty,
                        FileName = a.FileName ?? string.Empty,
                        FileUrl = a.FileUrl ?? string.Empty,
                        FileType = a.FileType ?? string.Empty,
                        FileSize = a.FileSize
                    }).ToList() ?? new List<MessageAttachmentDto>(),
                    ReplyToMessageId = message.ReplyToMessageId?.ToString(),
                    CreatedAt = message.CreatedAt,
                    UpdatedAt = message.UpdatedAt,
                    IsEdited = message.IsEdited,
                    IsDeleted = message.IsDeleted,
                    ReadByUserIds = message.ReadByUserIds ?? new List<string>()
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MapToMessageDto] Error mapping message {message?.Id}: {ex.Message}");
                return new ChatMessageDto();
            }
        }

        public async Task<List<ChatRoomResponseDto>> GetAllChatRoomsAsync(string? currentUserId = null)
        {
            var chatRooms = await _chatRoomRepository.GetAllAsync();
            var result = new List<ChatRoomResponseDto>();

            foreach (var room in chatRooms)
            {
                result.Add(await MapToResponseDto(room, currentUserId));
            }

            // Sắp xếp theo thứ tự hoạt động gần nhất: LastMessageAt giảm dần, nếu null thì CreatedAt giảm dần
            result = result.OrderByDescending(r => r.LastMessageAt ?? r.CreatedAt).ToList();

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

        public async Task<int> MigrateExistingRoomsToAIModeAsync()
        {
            Console.WriteLine("[MigrateExistingRoomsToAIModeAsync] Starting migration to AI mode...");
            
            // Get all chat rooms with Human mode
            var allRooms = await _chatRoomRepository.GetAllAsync();
            var humanModeRooms = allRooms.Where(r => r.Mode == SharedPref.Enums.ChatRoomMode.Human).ToList();
            
            Console.WriteLine($"[MigrateExistingRoomsToAIModeAsync] Found {humanModeRooms.Count} rooms with Human mode");
            
            int updatedCount = 0;
            foreach (var room in humanModeRooms)
            {
                try
                {
                    room.Mode = SharedPref.Enums.ChatRoomMode.AI;
                    room.UpdatedAt = DateTime.UtcNow;
                    
                    await _chatRoomRepository.UpdateAsync(room);
                    updatedCount++;
                    
                    Console.WriteLine($"[MigrateExistingRoomsToAIModeAsync] Updated room {room.Id} to AI mode");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[MigrateExistingRoomsToAIModeAsync] Failed to update room {room.Id}: {ex.Message}");
                }
            }
            
            Console.WriteLine($"[MigrateExistingRoomsToAIModeAsync] Migration completed. Updated {updatedCount} rooms");
            return updatedCount;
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