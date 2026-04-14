using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

public class MensajeSend
{
    //añado validaciones con DataAnnotations, para descartar peticiones que
    //no cumplan los requisitos mínimos sin necesidad de llegar al controlador

    //el texto del mensaje es obligatorio, no puede estar vacío ni exceder 500 caracteres
    [Required(ErrorMessage = "El texto del mensaje es obligatorio")]
    [MinLength(1, ErrorMessage = "El mensaje no puede estar vacío")]
    [MaxLength(500, ErrorMessage = "El mensaje no puede exceder 500 caracteres")]
    public string Texto { get; set; } = null!;

    //el ID del partido al que se refiere el mensaje es obligatorio y debe ser un número positivo
    [Required(ErrorMessage = "El ID del partido es obligatorio")]
    [Range(1, int.MaxValue, ErrorMessage = "El ID del partido debe ser válido")]
    public int PartidoId { get; set; }
}
