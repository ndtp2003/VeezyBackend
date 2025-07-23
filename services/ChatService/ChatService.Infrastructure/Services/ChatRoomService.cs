using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using ChatService.Domain.Entities;
using ChatService.Infrastructure.Repositories;
using ChatService.Infrastructure.Services;

namespace ChatService.Infrastructure.Services
{
    public class ChatRoomService : IChatRoomService
    {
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
                responseRooms.Add(await MapToResponseDto(room));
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
                        Participants = participants
                    });
                }
            }
            return result;
        }

        private async Task<ChatRoomResponseDto> MapToResponseDto(ChatRoom room)
        {
            var participants = await GetRoomParticipantsAsync(room.Id.ToString());
            var lastMessage = room.LastMessageId.HasValue ? await _messageRepository.GetByIdAsync(room.LastMessageId.Value.ToString()) : null;
            var unreadCount = await GetUnreadCountAsync(room.Id.ToString(), room.CreatedByUserId);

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
                LastMessageId = room.LastMessageId?.ToString()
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

        public async Task<List<ChatRoomResponseDto>> GetAllChatRoomsAsync()
        {
            var chatRooms = await _chatRoomRepository.GetAllAsync();
            var result = new List<ChatRoomResponseDto>();

            foreach (var room in chatRooms)
            {
                result.Add(await MapToResponseDto(room));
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
    }
} 