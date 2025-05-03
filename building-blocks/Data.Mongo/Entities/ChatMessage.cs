using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class ChatMessage
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid ChatMessageId { get; set; }

        [BsonElement("roomId")]
        public string RoomId { get; set; } = null!;

        [BsonElement("senderId")]
        public string SenderId { get; set; } = null!;

        [BsonElement("senderRole")]
        [BsonRepresentation(BsonType.String)]
        public Role SenderRole { get; set; }

        [BsonElement("message")]
        public string Message { get; set; } = string.Empty;

        [BsonElement("attachments")]
        public List<string> Attachments { get; set; } = new();

        [BsonElement("sentAt")]
        public DateTime SentAt { get; set; }

        public DateTime GetSentAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(SentAt);
    }
}