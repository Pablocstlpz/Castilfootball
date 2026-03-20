using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Backend_CSharp.Models; // Esto indica que el archivo vive en la carpeta Models

public class Usuario
{
    // --- IDENTIFICADOR ÚNICO ---
    [BsonId] // Le dice a Mongo: "Este es el campo _id"
    [BsonRepresentation(BsonType.ObjectId)] // Convierte el código raro de Mongo en un string de C#
    public string? Id { get; set; }


    // --- DATOS BÁSICOS (Lo que ya tenemos) ---
    public string Nombre { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;


    // --- DATOS QUE SE SUELEN AÑADIR EN PROYECTOS REALES (Comentados) ---

    /* public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty; // ¡Siempre encriptada!
    
    // Para saber cuándo se registró el usuario
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
    
    // Para saber si el usuario ha verificado su cuenta
    public bool EstaActivo { get; set; } = true;

    // Si el usuario tiene una lista de cosas (ej. tareas, compras)
    // public List<string> Etiquetas { get; set; } = new();
    */
}