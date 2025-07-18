using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace ChatService.Domain.Entities
{
    public class ChatUser
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty; // UserId từ database chính

        [Required]
        public string AccountId { get; set; } = string.Empty; // AccountId từ database chính

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string UserName { get; set; } = string.Empty; // Username cho chat

        [Required]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Phone { get; set; }

        public string? AvatarUrl { get; set; }

        public string Role { get; set; } = "Customer"; // Admin, EventManager, Customer

        public bool IsActive { get; set; } = true;

        public bool IsOnline { get; set; } = false;

        public DateTime? LastSeenAt { get; set; }

        public DateTime? LastActiveAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Sync info
        public DateTime? LastSyncedAt { get; set; }

        public string? SyncSource { get; set; } = "MainDB";

        // Metadata
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
    }
} 