using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

//BsonIgnoreExtraElements hace que si en la base de datos hay campos que no
//están definidos en este modelo, se ignoren sin lanzar error
[BsonIgnoreExtraElements]
public class Usuario
{
    //IDENTIFICADOR ÚNICO DE USUARIO _id
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    //DATOS USUARIO
    //la imagen de perfil es opcional
    public string? ImagenPerfil { get; set; }

    //el nombre es obligatorio
    [Required(ErrorMessage = "El nombre es obligatorio")]
    public string Nombre { get; set; } = null!;

    //el email es obligatorio y debe tener formato válido
    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Email no válido")]
    public string Email { get; set; } = null!;

    //la contraseña es obligatoria y debe tener al menos 8 caracteres
    [Required(ErrorMessage = "Debes introducir una contraseña")]
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
    public string Password { get; set; } = null!;

    //ESTADÍSTICAS USUARIO
    //puntos totales acumulados
    public int Puntos { get; set; } = 0;

    //número total de porras realizadas
    public int Porras { get; set; } = 0;

    //número de porras acertadas
    public int Acertadas { get; set; } = 0;

    //número de porras falladas
    public int Falladas { get; set; } = 0;

    //número de porras nulas/empatadas en puntuación
    public int Nulas { get; set; } = 0;

    //posición del usuario en la clasificación general
    public int PosicionGeneral { get; set; } = 0;

    public bool EmailVerificado { get; set; } = false;
}