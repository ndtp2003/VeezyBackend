using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ChatService.Domain.Entities
{
    public class ChatMessage
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;
        
        public string RoomId { get; set; } = string.Empty;
        public string SenderUserId { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public MessageType Type { get; set; } = MessageType.Text;
        public List<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();
        public string? ReplyToMessageId { get; set; }
        public List<string> ReadByUserIds { get; set; } = new List<string>();
        public Dictionary<string, List<string>> Reactions { get; set; } = new Dictionary<string, List<string>>();
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        public bool IsEdited { get; set; } = false;
        public bool IsDeleted { get; set; } = false;
        public List<string> MentionedUserIds { get; set; } = new List<string>(); // userId được tag
    }

    public class MessageAttachment
    {
        public string Id { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string FileUrl { get; set; } = string.Empty;
        public string FileType { get; set; } = string.Empty;
        public long FileSize { get; set; }
    }

    public enum MessageType
    {
        Text,
        Image,
        File,
        Audio,
        Video,
        Location
    }
} 