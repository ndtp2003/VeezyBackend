using ChatService.Application.DTOs;
using ChatService.Application.Interfaces;
using ChatService.Domain.Entities;
using ChatService.Infrastructure.Repositories;
using ChatService.Infrastructure.Services;

namespace ChatService.Infrastructure.Services
{
    public class ChatMessageService : IChatMessageService
    {
        private readonly IChatMessageRepository _messageRepository;
        private readonly IChatRoomRepository _roomRepository;
        private readonly IUserSyncService _userSyncService;
        private readonly ChatService.Application.Interfaces.INotificationService _notificationService;

        public ChatMessageService(
            IChatMessageRepository messageRepository,
            IChatRoomRepository roomRepository,
            IUserSyncService userSyncService,
            ChatService.Application.Interfaces.INotificationService notificationService)
        {
            _messageRepository = messageRepository;
            _roomRepository = roomRepository;
            _userSyncService = userSyncService;
            _notificationService = notificationService;
        }

        public async Task<ChatMessageDto> SendMessageAsync(CreateMessageDto createDto)
        {
            var roomId = createDto.RoomId;
            string? replyToMessageId = createDto.ReplyToMessageId;
            if (!string.IsNullOrEmpty(replyToMessageId))
                replyToMessageId = createDto.ReplyToMessageId;
            
            // Verify user is in the room (skip for system users like AI bot)
            bool isSystemUser = createDto.SenderUserId.StartsWith("system-");
            if (!isSystemUser && !await _roomRepository.IsUserInRoomAsync(roomId, createDto.SenderUserId))
                throw new UnauthorizedAccessException("User is not a participant of this room");
            
            // Sync sender user (skip for system users)
            if (!isSystemUser)
                await _userSyncService.SyncUserAsync(createDto.SenderUserId);
            var message = new ChatMessage
            {
                Id = Guid.NewGuid().ToString(),
                RoomId = roomId,
                SenderUserId = createDto.SenderUserId,
                Content = createDto.Content,
                Type = (MessageType)createDto.Type,
                Attachments = createDto.Attachments?.Select(a => new MessageAttachment
                {
                    Id = a.Id,
                    FileName = a.FileName,
                    FileUrl = a.FileUrl,
                    FileType = a.FileType,
                    FileSize = a.FileSize
                }).ToList() ?? new List<MessageAttachment>(),
                MentionedUserIds = createDto.MentionedUserIds ?? new List<string>(),
                ReplyToMessageId = !string.IsNullOrEmpty(replyToMessageId) ? replyToMessageId : null,
                ReadByUserIds = new List<string> { createDto.SenderUserId },
                Reactions = new Dictionary<string, List<string>>(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            var createdMessage = await _messageRepository.CreateAsync(message);
            // Update room's last message
            await _roomRepository.UpdateLastMessageAsync(roomId, createdMessage.Id, createdMessage.CreatedAt);
            var messageDto = await MapToResponseDto(createdMessage);
            
            // Send notification to other participants in the room
            await SendChatNotificationAsync(roomId, createDto.SenderUserId, messageDto);
            
            return messageDto;
        }

        public async Task<ChatMessageDto> GetMessageByIdAsync(string messageId)
        {
            var message = await _messageRepository.GetByIdAsync(messageId);
            if (message == null)
                throw new ArgumentException("Message not found");
            return await MapToResponseDto(message);
        }

        public async Task<PaginatedResponseDto<ChatMessageDto>> GetRoomMessagesAsync(string roomId, PaginationDto pagination)
        {
            // Verify room exists
            var room = await _roomRepository.GetByIdAsync(roomId);
            if (room == null)
                throw new ArgumentException("Chat room not found");
            var skip = (pagination.Page - 1) * pagination.PageSize;
            var messages = await _messageRepository.GetByRoomIdAsync(roomId, skip, pagination.PageSize);
            // Get total count for pagination
            var totalMessages = await _messageRepository.GetByRoomIdAsync(roomId, 0, int.MaxValue);
            var totalItems = totalMessages.Count;
            var messageDtos = new List<ChatMessageDto>();
            foreach (var message in messages)
            {
                messageDtos.Add(await MapToResponseDto(message));
            }
            return new PaginatedResponseDto<ChatMessageDto>
            {
                Items = messageDtos,
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling((double)totalItems / pagination.PageSize),
                CurrentPage = pagination.Page,
                HasNextPage = pagination.Page * pagination.PageSize < totalItems,
                HasPreviousPage = pagination.Page > 1
            };
        }

        public async Task<ChatMessageDto> UpdateMessageAsync(string messageId, UpdateMessageDto updateDto, string userId)
        {
            var message = await _messageRepository.GetByIdAsync(messageId);
            if (message == null)
                throw new ArgumentException("Message not found");
            if (message.SenderUserId != userId)
                throw new UnauthorizedAccessException("Only message sender can update the message");
            message.Content = updateDto.Content;
            message.IsEdited = true;
            message.UpdatedAt = DateTime.UtcNow;
            var updatedMessage = await _messageRepository.UpdateAsync(message);
            return await MapToResponseDto(updatedMessage);
        }

        public async Task<bool> DeleteMessageAsync(string messageId, string userId)
        {
            var message = await _messageRepository.GetByIdAsync(messageId);
            if (message == null)
                return false;
            if (message.SenderUserId != userId)
                throw new UnauthorizedAccessException("Only message sender can delete the message");
            message.IsDeleted = true;
            message.UpdatedAt = DateTime.UtcNow;
            await _messageRepository.UpdateAsync(message);
            return true;
        }

        public async Task<bool> MarkMessageAsReadAsync(string messageId, string userId)
        {
            return await _messageRepository.MarkAsReadAsync(messageId, userId);
        }

        public async Task<bool> MarkRoomMessagesAsReadAsync(string roomId, string userId)
        {
            return await _messageRepository.MarkRoomMessagesAsReadAsync(roomId, userId);
        }

        public async Task<List<ChatMessageDto>> GetUnreadMessagesAsync(string roomId, string userId)
        {
            var messages = await _messageRepository.GetUnreadMessagesAsync(roomId, userId);
            return messages.Select(async m => await MapToResponseDto(m)).Select(t => t.Result).ToList();
        }

        public async Task<bool> ReactToMessageAsync(string messageId, string userId, string reaction)
        {
            return await _messageRepository.AddReactionAsync(messageId, userId, reaction);
        }

        public async Task<bool> RemoveReactionAsync(string messageId, string userId, string reaction)
        {
            return await _messageRepository.RemoveReactionAsync(messageId, userId, reaction);
        }

        public async Task<List<string>> GetMessageReactionsAsync(string messageId)
        {
            return await _messageRepository.GetMessageReactionsAsync(messageId);
        }

        private async Task<ChatMessageDto> MapToResponseDto(ChatMessage message)
        {
            var senderUser = await _userSyncService.GetChatUserAsync(message.SenderUserId);
            ChatMessageDto? replyToMessage = null;
            if (!string.IsNullOrEmpty(message.ReplyToMessageId))
            {
                var replyMessage = await _messageRepository.GetByIdAsync(message.ReplyToMessageId);
                if (replyMessage != null)
                {
                    replyToMessage = await MapToResponseDto(replyMessage);
                }
            }

            // Handle special system users like AI bot
            string senderUserName;
            string? senderAvatarUrl = null;
            
            if (message.SenderUserId == "system-ai-bot")
            {
                senderUserName = "AI Assistant";
                // You can add a specific avatar URL for AI bot if needed
                // senderAvatarUrl = "/assets/ai-assistant-avatar.png";
            }
            else
            {
                senderUserName = senderUser?.UserName ?? "Unknown User";
                senderAvatarUrl = senderUser?.AvatarUrl;
            }

            return new ChatMessageDto
            {
                Id = message.Id,
                RoomId = message.RoomId,
                SenderUserId = message.SenderUserId,
                SenderUserName = senderUserName,
                SenderAvatarUrl = senderAvatarUrl,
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
                ReplyToMessageId = message.ReplyToMessageId,
                ReplyToMessage = replyToMessage,
                CreatedAt = message.CreatedAt,
                UpdatedAt = message.UpdatedAt,
                IsEdited = message.IsEdited,
                IsDeleted = message.IsDeleted,
                ReadByUserIds = message.ReadByUserIds,
                MentionedUserIds = message.MentionedUserIds
            };
        }

        private async Task SendChatNotificationAsync(string roomId, string senderId, ChatMessageDto messageDto)
        {
            try
            {
                // Get room participants
                var room = await _roomRepository.GetByIdAsync(roomId);
                if (room == null) return;

                // Get all participants except the sender
                var participantUserIds = room.ParticipantIds.Where(userId => userId != senderId).ToList();
                
                if (!participantUserIds.Any()) return;

                // Get sender info
                var senderUser = await _userSyncService.GetChatUserAsync(senderId);
                var senderName = senderUser?.UserName ?? "Unknown User";

                // Create message preview (limit to 100 characters)
                var messagePreview = messageDto.Content.Length > 100 
                    ? messageDto.Content.Substring(0, 100) + "..." 
                    : messageDto.Content;

                // Send notification
                await _notificationService.SendChatMessageNotificationAsync(
                    participantUserIds,
                    roomId,
                    senderId,
                    senderName,
                    messagePreview,
                    $"/chat/{roomId}"
                );
            }
            catch (Exception ex)
            {
                // Log error but don't throw - notifications are not critical for chat functionality
                Console.WriteLine($"[ChatMessageService] Error sending notification: {ex.Message}");
            }
        }
    }
} 