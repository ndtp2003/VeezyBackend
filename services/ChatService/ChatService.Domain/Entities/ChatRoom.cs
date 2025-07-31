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
        
        // AI Chat Integration properties
        public bool IsAIRoom { get; set; } = false; // Đánh dấu đây là AI chatroom
        public string? LinkedAdminRoomId { get; set; } // ID của admin room được tự động tạo song song
        public DateTime? TransferredToAdminAt { get; set; } // Thời điểm user chuyển sang chat với admin
        public bool IsTransferredToAdmin { get; set; } = false; // Đánh dấu đã chuyển sang admin

        // Chat room mode: AI or Human
        public SharedPref.Enums.ChatRoomMode Mode { get; set; } = SharedPref.Enums.ChatRoomMode.AI;
    }

    public enum ChatRoomType
    {
        Private,
        Group,
        Event,
        AISupport // Loại room mới cho AI chatbot
    }
} 