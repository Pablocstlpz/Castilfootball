using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

/// <summary>
/// DTO para crear/actualizar una porra desde el frontend.
/// Solo contiene datos que el usuario puede enviar de forma segura.
/// Datos sensibles (UsuarioId, FechaPorra, Procesada, PuntosGanados) los asigna el backend.
/// </summary>
public class PorraSend
{
    [Required(ErrorMessage = "El ID del partido es obligatorio")]
    [Range(1, int.MaxValue, ErrorMessage = "El ID del partido debe ser válido")]
    public int PartidoId { get; set; }
    
    [Required(ErrorMessage = "El nombre del equipo local es obligatorio")]
    public string HomeTeam { get; set; } = null!;

    [Required(ErrorMessage = "El nombre del equipo visitante es obligatorio")]
    public string AwayTeam { get; set; } = null!;

    [Required(ErrorMessage = "La imagen del equipo local es obligatoria")]
    public string ImagenHomeTeam { get; set; } = null!;

    [Required(ErrorMessage = "La imagen del equipo visitante es obligatoria")]
    public string ImagenAwayTeam { get; set; } = null!;

    [Required(ErrorMessage = "Los goles del equipo local son obligatorios")]
    [Range(0, 100, ErrorMessage = "Los goles deben estar entre 0 y 100")]
    public int GolesHome { get; set; }

    [Required(ErrorMessage = "Los goles del equipo visitante son obligatorios")]
    [Range(0, 100, ErrorMessage = "Los goles deben estar entre 0 y 100")]
    public int GolesAway { get; set; }

    
}
