using System.ComponentModel.DataAnnotations;
using ChatService.Domain.Entities;
using SharedPref.Enums;

namespace ChatService.Application.DTOs
{
    public class CreateChatRoomDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;
        
        public string? Description { get; set; }
        
        [Required]
        public string CreatedByUserId { get; set; } = string.Empty;
        
        public List<string> ParticipantUserIds { get; set; } = new List<string>();
        
        public ChatRoomType Type { get; set; } = ChatRoomType.Private;
    }

    public class UpdateChatRoomDto
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
    }

    public class ChatRoomResponseDto
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string CreatedByUserId { get; set; } = string.Empty;
        public string CreatedByUserName { get; set; } = string.Empty;
        public ChatRoomType Type { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<ChatParticipantDto> Participants { get; set; } = new List<ChatParticipantDto>();
        public ChatMessageDto? LastMessage { get; set; }
        public DateTime? LastMessageAt { get; set; } // Thêm field để sắp xếp theo hoạt động gần nhất
        public int UnreadCount { get; set; }
        public List<string> CoLeaderIds { get; set; } = new List<string>(); // Danh sách userId phó nhóm
        public string? LastMessageId { get; set; } // Thêm trường này nếu cần
        public string? EventId { get; set; } // Thêm EventId để sync event managers
        public SharedPref.Enums.ChatRoomMode Mode { get; set; } = SharedPref.Enums.ChatRoomMode.AI;
    }

    public class ChatParticipantDto
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public DateTime JoinedAt { get; set; }
        public bool IsOnline { get; set; }
        public string Role { get; set; } = "member"; // owner, co-leader, member
    }

    public class CreatePrivateRoomDto
    {
        [Required]
        public string UserId1 { get; set; } = string.Empty;
        [Required]
        public string UserId2 { get; set; } = string.Empty;
    }

    public class CreateUserEventManagerRoomDto
    {
        [Required]
        public string EventId { get; set; } = string.Empty;
    }

    public class CreateEventRoomDto
    {
        [Required]
        public string EventId { get; set; } = string.Empty;
        [Required]
        public string OwnerId { get; set; } = string.Empty;
        public List<string> CoLeaders { get; set; } = new List<string>(); // tối đa 3
        public List<string> Collaborators { get; set; } = new List<string>();
        [Required]
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class ChatRoomWithUserRoleDto
    {
        public string RoomId { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public List<ChatParticipantWithRoleDto> Participants { get; set; } = new List<ChatParticipantWithRoleDto>();
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public SharedPref.Enums.ChatRoomMode Mode { get; set; } = SharedPref.Enums.ChatRoomMode.AI;
    }

    public class ChatParticipantWithRoleDto
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string Role { get; set; } = string.Empty; // owner, admin, member, ...
    }

    public class EventChatRoomAccessDto
    {
        public string EventId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string UserRole { get; set; } = string.Empty; // Admin, EventManager, User
        public bool HasAccess { get; set; }
        public string AccessReason { get; set; } = string.Empty;
        public ChatRoomResponseDto? ChatRoom { get; set; }
    }

} 