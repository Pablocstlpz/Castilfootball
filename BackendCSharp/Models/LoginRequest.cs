using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

//DTO para login (email + password)
public class LoginRequest
{
    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Email no válido")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Debes introducir una contraseña")]
    public string Password { get; set; } = null!;
}
