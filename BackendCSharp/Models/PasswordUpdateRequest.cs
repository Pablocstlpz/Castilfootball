using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

public class PasswordUpdateRequest
{
    [Required(ErrorMessage = "La contraseña actual es obligatoria")]
    public string CurrentPassword { get; set; } = null!;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria")]
    public string NuevaPassword { get; set; } = null!;
}
