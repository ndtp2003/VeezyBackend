using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Utils;

namespace Data.Mongo.Entities;

public class Follow
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid FollowId { get; set; }

    [BsonElement("followerId")]
    [BsonRepresentation(BsonType.String)]
    public Guid FollowerId { get; set; }  // User who follows

    [BsonElement("followingId")]
    [BsonRepresentation(BsonType.String)]
    public Guid FollowingId { get; set; }  // Event Manager being followed

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("isActive")]
    public bool IsActive { get; set; }

    // Phương thức lấy thời gian theo giờ Việt Nam (UTC+7)
    public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
}

