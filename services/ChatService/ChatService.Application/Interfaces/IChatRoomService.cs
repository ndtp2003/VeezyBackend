using ChatService.Application.DTOs;

namespace ChatService.Application.Interfaces
{
    public interface IChatRoomService
    {
        // For SignalR mode switching and direct room manipulation
        Task<ChatRoomResponseDto> GetByIdAsync(string roomId);
        Task<ChatRoomResponseDto> UpdateAsync(ChatRoomResponseDto roomDto);
        Task<ChatRoomResponseDto> CreateChatRoomAsync(CreateChatRoomDto createDto);
        Task<ChatRoomResponseDto> CreatePrivateRoomAsync(string userId1, string userId2);
        Task<ChatRoomResponseDto> CreateUserEventManagerRoomAsync(string eventId, string userId);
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
        Task<string?> GetUserIdByAccountIdAsync(string accountId);
        Task<string?> GetAnyAdminUserIdAsync();
        Task<ChatRoomResponseDto> CreatePrivateRoomWithAllAdminsAsync(string userId);
        // NEW: Get all chat rooms between user and admin (admin only)
        Task<List<ChatRoomWithUserRoleDto>> GetAllUserAdminChatRoomsAsync();
        
        // NEW: Get all chat rooms for event manager (event manager only)
        Task<List<ChatRoomWithUserRoleDto>> GetEventManagerChatRoomsAsync(string accountId);
        
        // NEW: Get chat room by event ID with authorization (only event managers and admins)
        Task<ChatRoomResponseDto?> GetEventChatRoomAsync(string eventId, string accountId);
        
        // NEW: Get all chat rooms of an event (only event managers and admins)
        Task<List<ChatRoomResponseDto>> GetEventChatRoomsAsync(string eventId, string accountId);
        
        // NEW: Check if user has access to event chat room (for validation)
        Task<bool> CanAccessEventChatRoomAsync(string eventId, string accountId);
        
        // AI Chat Integration methods
        Task<ChatRoomResponseDto> CreateOrGetAIChatRoomAsync(string userId);
        Task<ChatRoomResponseDto> TransferAIToAdminAsync(string aiRoomId, string userId);
        Task<ChatRoomResponseDto?> GetLinkedAdminRoomAsync(string aiRoomId);
        Task<bool> SyncMessageToAdminRoomAsync(string aiRoomId, string messageContent, string senderUserId, bool isAIResponse = false);
        
        // Admin methods
        Task<List<ChatRoomResponseDto>> GetAllChatRoomsAsync(string? currentUserId = null);
        Task<int> GetTotalRoomsCountAsync();
        Task<int> GetActiveRoomsCountAsync();

        // Update chat room mode (AI/Human)
        Task<ChatRoomResponseDto> UpdateRoomModeAsync(string roomId, SharedPref.Enums.ChatRoomMode mode);
    }
} 