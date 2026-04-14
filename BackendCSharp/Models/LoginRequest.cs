using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

//DTO para login (email + password)
public class LoginRequest
{
    //añado validaciones con DataAnnotations, para descartar peticiones que
    //no cumplan los requisitos mínimos sin necesidad de llegar al controlador

    //el email es obligatorio y debe tener formato de email
    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Email no válido")]
    public string Email { get; set; } = null!;

    //la contraseña es obligatoria y debe cumplir requisitos de seguridad de registro del frontend
    [Required(ErrorMessage = "Debes introducir una contraseña")]
    //mínimo 8 caracteres, al menos una mayúscula y un carácter especial
    [StringLength(int.MaxValue, MinimumLength = 8, ErrorMessage = "La contraseña debe tener mínimo 8 caracteres")]
    [RegularExpression(@"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{8,}$", ErrorMessage = "La contraseña debe contener al menos una mayúscula y un carácter especial")]
    public string Password { get; set; } = null!;
}
