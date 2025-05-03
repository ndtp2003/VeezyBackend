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
        public string UserId { get; set; } = null!;

        [BsonElement("eventId")]
        public string EventId { get; set; } = null!;

        [BsonElement("createAt")]
        public DateTime CreateAt { get; set; }

        public DateTime GetCreateAtInVietnamTime() => TimeUtils.ConvertToVietnamTime(CreateAt);
    }
}
