using System.ComponentModel.DataAnnotations;

namespace Backend_CSharp.Models;

public class PasswordUpdateRequest
{
    //añado validaciones con DataAnnotations, para descartar peticiones que
    //no cumplan los requisitos mínimos sin necesidad de llegar al controlador

    //la contraseña actual es obligatoria y debe cumplir requisitos de seguridad
    //requisitos sincronizados con frontend: mín 8 caracteres, 1 mayúscula, 1 carácter especial
    [Required(ErrorMessage = "La contraseña actual es obligatoria")]
    [StringLength(int.MaxValue, MinimumLength = 8, ErrorMessage = "La contraseña debe tener mínimo 8 caracteres")]
    [RegularExpression(@"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{8,}$", ErrorMessage = "La contraseña debe contener al menos una mayúscula y un carácter especial")]
    public string CurrentPassword { get; set; } = null!;

    //la nueva contraseña es obligatoria y debe cumplir requisitos de seguridad
    //requisitos sincronizados con frontend: mín 8 caracteres, 1 mayúscula, 1 carácter especial
    [Required(ErrorMessage = "La nueva contraseña es obligatoria")]
    [StringLength(int.MaxValue, MinimumLength = 8, ErrorMessage = "La contraseña debe tener mínimo 8 caracteres")]
    [RegularExpression(@"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{8,}$", ErrorMessage = "La contraseña debe contener al menos una mayúscula y un carácter especial")]
    public string NuevaPassword { get; set; } = null!;
}
