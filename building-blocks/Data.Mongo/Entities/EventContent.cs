using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Data.Mongo.Entities
{
    public class EventContent
    {
        [BsonElement("position")]
        public int Position { get; set; }

        [BsonElement("description")]
        [BsonIgnoreIfNull]
        public string? Description { get; set; }

        [BsonElement("imageUrl")]
        [BsonIgnoreIfNull]
        public string? ImageUrl { get; set; }

        // Validate position between 1-5
        public bool IsValidPosition()
        {
            return Position >= 1 && Position <= 5;
        }
    }
} 