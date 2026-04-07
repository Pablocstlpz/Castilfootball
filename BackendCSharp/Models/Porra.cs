using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

[BsonIgnoreExtraElements]
public class Porra
{
    // --- IDENTIFICADOR ÚNICO DE LA APUESTA ---
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [BsonIgnore] // Esto hace que NO se guarde en la base de datos
    public DateTime FechaPartido { get; set; }

    // --- RELACIONES (IDs de otras tablas) ---

    [Required(ErrorMessage = "El ID del usuario es obligatorio")]
    public string UsuarioId { get; set; } = null!;

    [Required(ErrorMessage = "El ID del partido es obligatorio")]
    public int PartidoId { get; set; }

    // --- DATOS DE LOS EQUIPOS ---

    [Required(ErrorMessage = "Los datos de los equipos son obligatorios")]
    public Equipos Equipos { get; set; } = null!;

    // --- EL PRONÓSTICO ---

    [Required(ErrorMessage = "Debes indicar los goles del equipo local")]
    [Range(0, 50, ErrorMessage = "Los goles no pueden ser negativos ni más de 50")]
    public int GolesHome { get; set; }

    [Required(ErrorMessage = "Debes indicar los goles del equipo visitante")]
    [Range(0, 50, ErrorMessage = "Los goles no pueden ser negativos ni más de 50")]
    public int GolesAway { get; set; }

    // --- METADATOS Y ESTADO ---

    [Required(ErrorMessage = "La fecha de apuesta es obligatoria")]
    public string FechaPorra { get; set; } = null!;

    public bool Procesada { get; set; } = false;

    public int PuntosGanados { get; set; } = 0;
}

public class Equipos
{
    [Required(ErrorMessage = "Los datos del equipo local son obligatorios")]
    public EquipoInfo Home { get; set; } = null!;

    [Required(ErrorMessage = "Los datos del equipo visitante son obligatorios")]
    public EquipoInfo Away { get; set; } = null!;
}

public class EquipoInfo
{
    [Required(ErrorMessage = "El nombre del equipo es obligatorio")]
    public string Nombre { get; set; } = null!;

    [Required(ErrorMessage = "El escudo del equipo es obligatorio")]
    public string EscudoUrl { get; set; } = null!;
}