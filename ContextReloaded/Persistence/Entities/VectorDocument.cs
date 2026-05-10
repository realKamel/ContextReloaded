using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ContextReloaded.Persistence.Entities;

public class VectorDocument
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    [BsonElement("text")]
    public string Text { get; set; } = string.Empty;

    [BsonElement("embedding")]
    public float[] Embedding { get; set; } = [];

    [BsonElement("fileName")]
    public string FileName { get; set; } = string.Empty;

    [BsonElement("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}