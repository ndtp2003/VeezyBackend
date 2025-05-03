using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class Account
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid AccountId { get; set; }

        [BsonElement("username")]
        public string Username { get; set; } = null!;

        [BsonElement("email")]
        public string Email { get; set; } = null!;

        [BsonElement("passwordHash")]
        public string PasswordHash { get; set; } = null!;

        [BsonElement("role")]
        [BsonRepresentation(BsonType.String)]
        public Role Role { get; set; }  // Enum

        [BsonElement("isActive")]
        public bool IsActive { get; set; }

        [BsonElement("isEmailVerified")]
        public bool IsEmailVerified { get; set; }

        [BsonElement("faceEmbedding")]
        [BsonIgnoreIfNull]
        public float[]? FaceEmbedding { get; set; }

        [BsonElement("isOnline")]
        public bool IsOnline { get; set; }

        [BsonElement("lastActiveAt")]
        public DateTime LastActiveAt { get; set; }

        [BsonElement("lastLoginDevice")]
        public string LastLoginDevice { get; set; } = string.Empty;

        [BsonElement("lastLoginIP")]
        [BsonIgnoreIfNull]
        public string? LastLoginIP { get; set; }

        [BsonElement("lastLoginLocation")]
        [BsonIgnoreIfNull]
        public string? LastLoginLocation { get; set; }

        [BsonElement("currentTokenId")]
        [BsonIgnoreIfNull]
        public string? CurrentTokenId { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        [BsonElement("lastLogin")]
        public DateTime LastLogin { get; set; }

        // Phương thức lấy thời gian last active theo giờ Việt Nam (UTC+7)
        public DateTime GetLastActiveAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(LastActiveAt);
        }

        // Phương thức lấy thời gian createdAt theo giờ Việt Nam (UTC+7)
        public DateTime GetCreatedAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(CreatedAt);
        }

        // Phương thức lấy thời gian last login theo giờ Việt Nam (UTC+7)
        public DateTime GetLastLoginInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(LastLogin);
        }
    }
}
