using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations; //importar para validaciones

namespace Backend_CSharp.Models; // Esto indica que el archivo vive en la carpeta Models

[BsonIgnoreExtraElements]
public class Usuario
{
    // --- IDENTIFICADOR ÚNICO ---
    [BsonId] // Le dice a Mongo: "Este es el campo _id"
    [BsonRepresentation(BsonType.ObjectId)] // Convierte el código raro de Mongo en un string de C#
    public string? Id { get; set; }

    // --- DATOS BÁSICOS (Lo que ya tenemos) ---
    //imagen perfil
    public string? ImagenPerfil { get; set; }

    //verificacion nombre
    [Required(ErrorMessage = "El nombre es obligatorio")]
    public string Nombre { get; set; } = null!;

    //verificacion email
    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Email no válido")]
    public string Email { get; set; } = null!;

    //verificacion password
    [Required(ErrorMessage = "Debes introducir una contraseña")]
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
    public string Password { get; set; } = null!;

    //puntos
    public int Puntos { get; set; } = 0;

    //porras
    public int Porras { get; set; } = 0;

    //acertadas
    public int Acertadas { get; set; } = 0;

    //falladas
    public int Falladas { get; set; } = 0;

    //nulas
    public int Nulas { get; set; } = 0;

    //posicion general
    public int PosicionGeneral { get; set; } = 0;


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