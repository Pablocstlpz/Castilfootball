using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

//BsonIgnoreExtraElements hace que si en la base de datos hay campos que no
//están definidos en este modelo, se ignoren sin lanzar error
[BsonIgnoreExtraElements]
public class Porra
{
    //_id PORRA
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    //esta fecha se usa solo en backend y no se guarda en MongoDB
    [BsonIgnore]
    public DateTime FechaPartido { get; set; }

    //RELACIONES (IDs DE OTRAS COLECCIONES)
    //id del usuario que hizo la porra
    [Required(ErrorMessage = "El ID del usuario es obligatorio")]
    public string UsuarioId { get; set; } = null!;

    //id del partido al que pertenece la porra
    [Required(ErrorMessage = "El ID del partido es obligatorio")]
    public int PartidoId { get; set; }

    //DATOS DE LOS EQUIPOS
    //datos de equipo local y visitante (nombre + escudo)
    [Required(ErrorMessage = "Los datos de los equipos son obligatorios")]
    public Equipos Equipos { get; set; } = null!;

    //PRONÓSTICO DEL USUARIO
    //goles pronosticados para el equipo local
    [Required(ErrorMessage = "Debes indicar los goles del equipo local")]
    [Range(0, 50, ErrorMessage = "Los goles no pueden ser negativos ni más de 50")]
    public int GolesHome { get; set; }

    //goles pronosticados para el equipo visitante
    [Required(ErrorMessage = "Debes indicar los goles del equipo visitante")]
    [Range(0, 50, ErrorMessage = "Los goles no pueden ser negativos ni más de 50")]
    public int GolesAway { get; set; }

    //METADATOS Y ESTADO DE LA PORRA
    //fecha en la que se creó o actualizó la porra
    [Required(ErrorMessage = "La fecha de la porra es obligatoria")]
    public string FechaPorra { get; set; } = null!;

    //indica si ya se procesó el resultado real del partido
    public bool Procesada { get; set; } = false;

    //puntos que ganó el usuario con esta porra
    public int PuntosGanados { get; set; } = 0;
}

public class Equipos
{
    //datos del equipo local
    [Required(ErrorMessage = "Los datos del equipo local son obligatorios")]
    public EquipoInfo Home { get; set; } = null!;

    //datos del equipo visitante
    [Required(ErrorMessage = "Los datos del equipo visitante son obligatorios")]
    public EquipoInfo Away { get; set; } = null!;
}

public class EquipoInfo
{
    //nombre del equipo
    [Required(ErrorMessage = "El nombre del equipo es obligatorio")]
    public string Nombre { get; set; } = null!;

    //url del escudo del equipo
    [Required(ErrorMessage = "El escudo del equipo es obligatorio")]
    public string EscudoUrl { get; set; } = null!;
}