using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class User
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid UserId { get; set; }

        [BsonElement("accountId")]
        public string AccountId { get; set; } = null!;

        [BsonElement("fullName")]
        public string FullName { get; set; } = null!;

        [BsonElement("phone")]
        public string? Phone { get; set; }

        [BsonElement("email")]
        public string Email { get; set; } = null!;

        [BsonElement("avatarUrl")]
        [BsonIgnoreIfNull]
        public string? AvatarUrl { get; set; }

        [BsonElement("gender")]
        [BsonRepresentation(BsonType.String)]
        public Gender Gender { get; set; } // enum

        [BsonElement("dob")]
        [BsonIgnoreIfNull]
        public DateTime? Dob { get; set; }

        [BsonElement("location")]
        [BsonIgnoreIfNull]
        public string? Location { get; set; }

        //[BsonElement("categories")]
        //public List<Category> Categories { get; set; } = new List<Category>();

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; }

        // Phương thức lấy giờ theo múi giờ Việt Nam (UTC+7)
        public DateTime GetCreatedAtInVietnamTime()
        {
            return TimeUtils.ConvertToVietnamTime(CreatedAt);
        }
    }
}
