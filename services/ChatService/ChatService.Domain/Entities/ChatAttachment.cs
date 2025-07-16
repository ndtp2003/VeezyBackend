using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace ChatService.Domain.Entities
{
    public class ChatAttachment
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid Id { get; set; } = Guid.NewGuid();

        [Required]
        public string MessageId { get; set; } = string.Empty;

        [Required]
        public string FileName { get; set; } = string.Empty;

        [Required]
        public string FileUrl { get; set; } = string.Empty;

        public string FileType { get; set; } = string.Empty; // MIME type

        public long FileSize { get; set; } = 0; // Bytes

        public string FileExtension { get; set; } = string.Empty;

        public string? ThumbnailUrl { get; set; }

        public int? Width { get; set; } // For images/videos

        public int? Height { get; set; } // For images/videos

        public int? Duration { get; set; } // For videos/audio (seconds)

        public string? Caption { get; set; }

        public bool IsProcessed { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ProcessedAt { get; set; }

        // Metadata
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
    }
} 