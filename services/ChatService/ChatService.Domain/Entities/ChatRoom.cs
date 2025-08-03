using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;
using SharedPref.Enums;

namespace ChatService.Domain.Entities
{
    public class ChatRoom
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid Id { get; set; }
        
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string CreatedByUserId { get; set; } = string.Empty;
        public List<string> ParticipantIds { get; set; } = new List<string>();
        public List<string> CoLeaderIds { get; set; } = new List<string>(); // Danh sách userId phó nhóm
        public ChatRoomType Type { get; set; } = ChatRoomType.Private;
        [BsonRepresentation(BsonType.String)]
        public Guid? LastMessageId { get; set; }
        public DateTime? LastMessageAt { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
        public string? EventId { get; set; } // Room group cho event sẽ có EventId, room private thì null
        
        // Chat room mode: AI or Human - Default to AI for new chat rooms
        public SharedPref.Enums.ChatRoomMode Mode { get; set; } = SharedPref.Enums.ChatRoomMode.AI;
    }

    public enum ChatRoomType
    {
        Private,
        Group,
        Event
    }
} 