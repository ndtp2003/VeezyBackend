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

        public async Task<ChatRoomResponseDto> CreateEventRoomAsync(CreateEventRoomDto dto)
        {
            // Kiểm tra đã có room cho event chưa
            var existing = await _chatRoomRepository.GetByEventIdAsync(dto.EventId);
            if (existing != null)
                return await MapToResponseDto(existing);
            // Tạo mới
            var participantIds = new List<string> { dto.OwnerId };
            participantIds.AddRange(dto.CoLeaders);
            participantIds.AddRange(dto.Collaborators);
            var room = new ChatRoom
            {
                Id = Guid.NewGuid(),
                Name = dto.Name,
                Description = dto.Description,
                CreatedByUserId = dto.OwnerId,
                Type = ChatRoomType.Group,
                ParticipantIds = participantIds.Distinct().ToList(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                EventId = dto.EventId
            };
            var created = await _chatRoomRepository.CreateAsync(room);
            await _chatRoomRepository.AddParticipantAsync(created.Id.ToString(), dto.OwnerId);
            foreach (var id in dto.CoLeaders.Take(3))
                await _chatRoomRepository.AddParticipantAsync(created.Id.ToString(), id);
            foreach (var id in dto.Collaborators)
                await _chatRoomRepository.AddParticipantAsync(created.Id.ToString(), id);
            return await MapToResponseDto(created);
        }

        public async Task<bool> DeleteEventRoomAsync(string eventId)
        {
            var room = await _chatRoomRepository.GetByEventIdAsync(eventId);
            if (room == null) return false;
            return await _chatRoomRepository.DeleteAsync(room.Id.ToString());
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

        public async Task<bool> SetCoLeadersAsync(string roomId, string ownerId, List<string> coLeaderIds)
        {
            var room = await _chatRoomRepository.GetByIdAsync(roomId);
            if (room == null) return false;
            if (room.CreatedByUserId != ownerId) throw new UnauthorizedAccessException("Only owner can set co-leaders");
            if (coLeaderIds.Count > 3) throw new ArgumentException("Maximum 3 co-leaders allowed");
            if (!coLeaderIds.All(id => room.ParticipantIds.Contains(id))) throw new ArgumentException("All co-leaders must be participants");
            room.CoLeaderIds = coLeaderIds.Distinct().ToList();
            await _chatRoomRepository.UpdateAsync(room);
            return true;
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
                Name = "Chat với admin",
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
    }
} 