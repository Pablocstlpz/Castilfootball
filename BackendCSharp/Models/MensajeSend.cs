using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

public class MensajeSend
{
    [Required(ErrorMessage = "El texto del mensaje es obligatorio")]
    [MinLength(1, ErrorMessage = "El mensaje no puede estar vacío")]
    [MaxLength(500, ErrorMessage = "El mensaje no puede exceder 500 caracteres")]
    public string Texto { get; set; } = null!;

    [Required(ErrorMessage = "El ID del partido es obligatorio")]
    [Range(1, int.MaxValue, ErrorMessage = "El ID del partido debe ser válido")]
    public int PartidoId { get; set; }
}
