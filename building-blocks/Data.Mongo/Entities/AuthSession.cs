using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Utils;

namespace Data.Mongo.Entities;

public class AuthSession
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid SessionId { get; set; }

    [BsonElement("accountId")]
    [BsonRepresentation(BsonType.String)]
    public Guid AccountId { get; set; }

    [BsonElement("refreshToken")]
    public string RefreshToken { get; set; } = null!;

    [BsonElement("deviceInfo")]
    public string DeviceInfo { get; set; } = null!;

    [BsonElement("ipAddress")]
    [BsonIgnoreIfNull]
    public string? IpAddress { get; set; }

    [BsonElement("location")]
    [BsonIgnoreIfNull]
    public string? Location { get; set; }

    [BsonElement("isActive")]
    public bool IsActive { get; set; }

    [BsonElement("expiresAt")]
    public DateTime ExpiresAt { get; set; }

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; }

    [BsonElement("lastUsedAt")]
    public DateTime LastUsedAt { get; set; }

    public DateTime GetCreatedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreatedAt);
    public DateTime GetLastUsedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(LastUsedAt);
    public DateTime GetExpiresAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(ExpiresAt);
}
