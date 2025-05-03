using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Utils;

namespace Data.Mongo.Entities;

public class AuthSession
{
    [BsonId]
    [BsonRepresentation(BsonType.String)]
    public Guid AuthId { get; set; }

    [BsonElement("accountId")]
    public string AccountId { get; set; } = null!;

    [BsonElement("accessTokenHash")]
    public string AccessTokenHash { get; set; } = null!;

    [BsonElement("refreshTokenHash")]
    [BsonIgnoreIfNull]
    public string? RefreshTokenHash { get; set; }

    [BsonElement("deviceInfo")]
    public string DeviceInfo { get; set; } = null!;

    [BsonElement("ipAddress")]
    [BsonIgnoreIfNull]
    public string? IpAddress { get; set; }

    [BsonElement("isRevoked")]
    public bool IsRevoked { get; set; }

    [BsonElement("issuedAt")]
    public DateTime IssuedAt { get; set; }

    [BsonElement("expiredAt")]
    public DateTime ExpiredAt { get; set; }

    [BsonElement("lastUsedAt")]
    public DateTime LastUsedAt { get; set; }

    [BsonElement("revokedAt")]
    [BsonIgnoreIfNull]
    public DateTime? RevokedAt { get; set; }

    [BsonElement("revokedBy")]
    [BsonIgnoreIfNull]
    public string? RevokedBy { get; set; }

    // Phương thức lấy giờ theo múi giờ Việt Nam (UTC+7)
    public DateTime GetIssuedAtInVietnamTime()
    {
        return TimeUtils.ConvertToVietnamTime(IssuedAt);
    }

    // Phương thức lấy giờ theo múi giờ Việt Nam (UTC+7)
    public DateTime GetExpiredAtInVietnamTime()
    {
        return TimeUtils.ConvertToVietnamTime(ExpiredAt);
    }

    // Phương thức lấy giờ theo múi giờ Việt Nam (UTC+7)
    public DateTime GetLastUsedAtInVietnamTime()
    {
        return TimeUtils.ConvertToVietnamTime(LastUsedAt);
    }

    // Phương thức lấy giờ theo múi giờ Việt Nam (UTC+7)
    public DateTime? GetRevokedAtInVietnamTime() => RevokedAt.HasValue ? TimeUtils.ConvertToVietnamTime(RevokedAt.Value) : null;
}
