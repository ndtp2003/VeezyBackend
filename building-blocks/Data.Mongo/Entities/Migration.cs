using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace Data.Mongo.Entities
{
    public class Migration
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid MigrationId { get; set; }

        [BsonElement("databaseVersion")]
        public string DatabaseVersion { get; set; } = null!;

        [BsonElement("description")]
        public string Description { get; set; } = null!;

        [BsonElement("dateUpdate")]
        public DateTime DateUpdate { get; set; }
    }
}
