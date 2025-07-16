using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace ChatService.Domain.Entities
{
    public class ChatParticipant
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid Id { get; set; }

        [Required]
        [BsonRepresentation(BsonType.String)]
        public Guid RoomId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public string Role { get; set; } = "Member"; // Admin, Moderator, Member

        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LeftAt { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? LastSeenAt { get; set; }

        public DateTime? LastReadAt { get; set; }

        [BsonRepresentation(BsonType.String)]
        public Guid? LastReadMessageId { get; set; }

        public int UnreadCount { get; set; } = 0;

        public bool IsMuted { get; set; } = false;

        public DateTime? MutedUntil { get; set; }

        public string? MutedBy { get; set; }

        public string? MuteReason { get; set; }

        public bool IsBlocked { get; set; } = false;

        public DateTime? BlockedAt { get; set; }

        public string? BlockedBy { get; set; }

        public string? BlockReason { get; set; }

        // Custom nickname in this room
        public string? Nickname { get; set; }

        // Metadata
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
    }
} 