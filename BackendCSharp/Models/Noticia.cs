using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

// Esta etiqueta es un "salvavidas". Le dice a C# que si en Mongo hay algún 
// campo raro que no hemos puesto aquí, simplemente lo ignore y no explote.
[BsonIgnoreExtraElements]
public class Noticia
{
    // --- IDENTIFICADOR ÚNICO ---
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    // --- DATOS BÁSICOS ---
    [BsonElement("titulo")] // <--- Aquí está la magia
    [Required(ErrorMessage = "El título es obligatorio")]
    public string Titulo { get; set; } = null!;

    [BsonElement("resumen")]
    [Required(ErrorMessage = "El resumen es obligatorio")]
    public string Resumen { get; set; } = null!;

    [BsonElement("contenido")]
    [Required(ErrorMessage = "El contenido es obligatorio")]
    public string Contenido { get; set; } = null!;

    [BsonElement("imagenUrl")]
    [Required(ErrorMessage = "La imagen es obligatoria")]
    public string ImagenUrl { get; set; } = null!;

    [BsonElement("categoria")]
    [Required(ErrorMessage = "La categoría es obligatoria")]
    public string Categoria { get; set; } = null!;

    [BsonElement("fechaPublicacion")]
    [Required(ErrorMessage = "La fecha de publicación es obligatoria")]
    public string FechaPublicacion { get; set; } = null!;

    [BsonElement("autor")]
    [Required(ErrorMessage = "El autor es obligatorio")]
    public string Autor { get; set; } = null!;
}