using ChatService.Application.DTOs;

namespace ChatService.Application.Interfaces
{
    public interface IChatMessageService
    {
        Task<ChatMessageDto> SendMessageAsync(CreateMessageDto createDto);
        Task<ChatMessageDto> GetMessageByIdAsync(string messageId);
        Task<PaginatedResponseDto<ChatMessageDto>> GetRoomMessagesAsync(string roomId, PaginationDto pagination);
        Task<ChatMessageDto> UpdateMessageAsync(string messageId, UpdateMessageDto updateDto, string userId);
        Task<bool> DeleteMessageAsync(string messageId, string userId);
        Task<bool> MarkMessageAsReadAsync(string messageId, string userId);
        Task<bool> MarkRoomMessagesAsReadAsync(string roomId, string userId);
        Task<List<ChatMessageDto>> GetUnreadMessagesAsync(string roomId, string userId);
        Task<bool> ReactToMessageAsync(string messageId, string userId, string reaction);
        Task<bool> RemoveReactionAsync(string messageId, string userId, string reaction);
        Task<List<string>> GetMessageReactionsAsync(string messageId);
    }
} 