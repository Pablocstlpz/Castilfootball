using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Backend_CSharp.Models
{
    [BsonIgnoreExtraElements]
    public class Mensaje
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        // El ID del partido en el que están comentando
        public int PartidoId { get; set; }

        // Datos del usuario que comenta
        public string UsuarioId { get; set; }
        [BsonIgnore]
        public string NombreUsuario { get; set; }
        [BsonIgnore]
        public string ImagenPerfil { get; set; }

        // El contenido del comentario
        public string Texto { get; set; }

        // Fecha para poder ordenarlos
        public DateTime Fecha { get; set; }
    }
}