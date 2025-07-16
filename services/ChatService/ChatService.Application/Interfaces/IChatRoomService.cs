using ChatService.Application.DTOs;

namespace ChatService.Application.Interfaces
{
    public interface IChatRoomService
    {
        Task<ChatRoomResponseDto> CreateChatRoomAsync(CreateChatRoomDto createDto);
        Task<ChatRoomResponseDto> CreatePrivateRoomAsync(string userId1, string userId2);
        Task<ChatRoomResponseDto> CreateEventRoomAsync(CreateEventRoomDto dto);
        Task<bool> DeleteEventRoomAsync(string eventId);
        Task<ChatRoomResponseDto> GetChatRoomByIdAsync(string roomId);
        Task<List<ChatRoomResponseDto>> GetUserChatRoomsAsync(string userId);
        Task<ChatRoomResponseDto> UpdateChatRoomAsync(string roomId, UpdateChatRoomDto updateDto, string userId);
        Task<bool> DeleteChatRoomAsync(string roomId, string userId);
        Task<bool> AddParticipantAsync(string roomId, string userId, string addedByUserId);
        Task<bool> RemoveParticipantAsync(string roomId, string userId, string removedByUserId);
        Task<bool> LeaveChatRoomAsync(string roomId, string userId);
        Task<List<ChatParticipantDto>> GetRoomParticipantsAsync(string roomId);
        Task<ChatRoomResponseDto?> GetPrivateChatRoomAsync(string userId1, string userId2);
        Task<bool> MarkRoomAsReadAsync(string roomId, string userId);
        Task<int> GetUnreadCountAsync(string roomId, string userId);
        Task<bool> SetCoLeadersAsync(string roomId, string ownerId, List<string> coLeaderIds);
        Task<string?> GetUserIdByAccountIdAsync(string accountId);
        Task<string?> GetAnyAdminUserIdAsync();
        Task<ChatRoomResponseDto> CreatePrivateRoomWithAllAdminsAsync(string userId);
    }
} 