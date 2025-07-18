using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class WishList
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid WishListId { get; set; }

        [BsonElement("userId")]
        [BsonRepresentation(BsonType.String)]
        public Guid UserId { get; set; }

        [BsonElement("eventId")]
        [BsonRepresentation(BsonType.String)]
        public Guid EventId { get; set; }

        [BsonElement("createAt")]
        public DateTime CreateAt { get; set; }

        public DateTime GetCreateAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreateAt);
    }
}
