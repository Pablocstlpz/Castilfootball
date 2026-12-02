using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

//BsonIgnoreExtraElements hace que si en la base de datos hay campos que no
//están definidos en este modelo, se ignoren sin lanzar error
[BsonIgnoreExtraElements]
public class Noticia
{
    //_id NOTICIA
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    //DATOS BÁSICOS
    //título principal de la noticia
    [BsonElement("titulo")] // en MongoDB el campo se llama "titulo"
    [Required(ErrorMessage = "El título es obligatorio")]
    public string Titulo { get; set; } = null!;

    //resumen corto para vista previa
    [BsonElement("resumen")]
    [Required(ErrorMessage = "El resumen es obligatorio")]
    public string Resumen { get; set; } = null!;

    //contenido completo de la noticia
    [BsonElement("contenido")]
    [Required(ErrorMessage = "El contenido es obligatorio")]
    public string Contenido { get; set; } = null!;

    //url de la imagen principal de la noticia
    [BsonElement("imagenUrl")]
    [Required(ErrorMessage = "La imagen es obligatoria")]
    public string ImagenUrl { get; set; } = null!;

    //categoría de la noticia (fútbol, mercado, etc.)
    [BsonElement("categoria")]
    [Required(ErrorMessage = "La categoría es obligatoria")]
    public string Categoria { get; set; } = null!;

    //fecha de publicación en formato texto/ISO según se guarde en backend
    [BsonElement("fechaPublicacion")]
    [Required(ErrorMessage = "La fecha de publicación es obligatoria")]
    public string FechaPublicacion { get; set; } = null!;

    //autor o fuente de la noticia
    [BsonElement("autor")]
    [Required(ErrorMessage = "El autor es obligatorio")]
    public string Autor { get; set; } = null!;
}