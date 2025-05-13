using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace IdentityService.Infrastructure.Entities
{
    public class VerificationCode
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid VerificationId { get; set; }

        [BsonElement("email")]
        public string Email { get; set; } = null!;

        [BsonElement("code")]
        public string Code { get; set; } = null!;

        [BsonElement("type")]
        public string Type { get; set; } = null!; // "EmailVerification" or "PasswordReset"

        [BsonElement("isUsed")]
        public bool IsUsed { get; set; }

        [BsonElement("expiresAt")]
        public DateTime ExpiresAt { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }
    }
} 