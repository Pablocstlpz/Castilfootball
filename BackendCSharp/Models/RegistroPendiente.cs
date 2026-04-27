using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Backend_CSharp.Models;

public class RegistroPendiente
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    public string Nombre { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Token { get; set; } = null!;
    public DateTime Expira { get; set; }
}
