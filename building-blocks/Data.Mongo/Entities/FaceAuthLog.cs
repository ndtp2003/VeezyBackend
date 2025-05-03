using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class FaceAuthLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid FaceAuthLogId { get; set; }

        [BsonElement("userId")]
        public string UserId { get; set; } = null!;

        [BsonElement("imageUrl")]
        public string ImageUrl { get; set; } = null!;

        [BsonElement("verified")]
        public bool Verified { get; set; }

        [BsonElement("verifiedAt")]
        public DateTime VerifiedAt { get; set; }

        [BsonElement("type")]
        [BsonRepresentation(BsonType.String)]
        public FaceAuthType Type { get; set; }

        public DateTime GetVerifiedAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(VerifiedAt);
    }
}
