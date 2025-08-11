using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ClientesMongoApi.Models
{
    public class Cliente
    {
        [BsonId, BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("nome")]
        public string Nome { get; set; } = default!;

        [BsonElement("email")]
        public string Email { get; set; } = default!;
    }
}
