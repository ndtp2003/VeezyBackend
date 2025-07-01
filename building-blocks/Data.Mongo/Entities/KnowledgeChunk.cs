using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Bson;

namespace Data.Mongo.Entities
{
    public class KnowledgeChunk
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public string KnowledgeChunkId { get; set; }

        [BsonElement("eventId")]
        [BsonRepresentation(BsonType.String)]
        public Guid EventId { get; set; }

        [BsonElement("content")]
        public string? Content { get; set; } = null!;

        [BsonElement("embedding")]
        [BsonIgnoreIfNull]
        public List<double>? Embedding { get; set; }
    }
}
