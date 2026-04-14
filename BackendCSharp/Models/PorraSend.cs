using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

public class PorraSend
{
    //añado validaciones con DataAnnotations, para descartar peticiones que
    //no cumplan los requisitos mínimos sin necesidad de llegar al controlador

    //el ID del partido al que se refiere la porra es obligatorio y debe ser un número positivo
    [Required(ErrorMessage = "El ID del partido es obligatorio")]
    [Range(1, int.MaxValue, ErrorMessage = "El ID del partido debe ser valido")]
    public int PartidoId { get; set; }
    
    //el nombre del equipo local es obligatorio
    [Required(ErrorMessage = "El nombre del equipo local es obligatorio")]
    public string HomeTeam { get; set; } = null!;

    //el nombre del equipo visitante es obligatorio
    [Required(ErrorMessage = "El nombre del equipo visitante es obligatorio")]
    public string AwayTeam { get; set; } = null!;

    //la imagen del equipo local es obligatoria
    [Required(ErrorMessage = "La imagen del equipo local es obligatoria")]
    public string ImagenHomeTeam { get; set; } = null!;

    //la imagen del equipo visitante es obligatoria
    [Required(ErrorMessage = "La imagen del equipo visitante es obligatoria")]
    public string ImagenAwayTeam { get; set; } = null!;

    //los goles del equipo local son obligatorios y deben estar entre 0 y 50
    [Required(ErrorMessage = "Los goles del equipo local son obligatorios")]
    [Range(0, 50, ErrorMessage = "Los goles deben estar entre 0 y 50")]
    public int GolesHome { get; set; }

    //los goles del equipo visitante son obligatorios y deben estar entre 0 y 50
    [Required(ErrorMessage = "Los goles del equipo visitante son obligatorios")]
    [Range(0, 50, ErrorMessage = "Los goles deben estar entre 0 y 50")]
    public int GolesAway { get; set; }

    
}
