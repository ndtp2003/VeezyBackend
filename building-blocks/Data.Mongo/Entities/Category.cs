using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SharedPref.Enums;
using SharedPref.Utils;

namespace Data.Mongo.Entities
{
    public class Category
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid CategoryId { get; set; }

        [BsonElement("categoryName")]
        public string CategoryName { get; set; } = null!;

        [BsonElement("categoryDescription")]
        [BsonIgnoreIfNull]
        public string? CategoryDescription { get; set; }

        [BsonElement("categoryIconUrl")]
        [BsonIgnoreIfNull]
        public string? CategoryIconUrl { get; set; }
    }
}

