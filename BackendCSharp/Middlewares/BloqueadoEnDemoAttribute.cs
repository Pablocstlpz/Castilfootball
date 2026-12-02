using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Backend_CSharp.Middlewares;

//BLOQUEO EN MODO DEMO
//con Demo:Activo = true, las acciones marcadas responden 403 sin ejecutarse.
//Se usa en lo que dejaría la demo rota o fea para el siguiente visitante: crear cuentas
//(enviaría correos), cambiar contraseña o nombre, borrar la cuenta o subir avatares.
//La configuración se lee en cada petición, así que no hace falta reiniciar para cambiarla.
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class BloqueadoEnDemoAttribute : ActionFilterAttribute
{
    //se ejecuta antes que la validación automática de [ApiController] (orden -2000):
    //en la demo se bloquea siempre, aunque el cuerpo venga mal
    public BloqueadoEnDemoAttribute()
    {
        Order = -3000;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var config = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        if (!config.GetValue("Demo:Activo", false))
        {
            return;
        }

        context.Result = new ObjectResult(new
        {
            message = "En la demo no se puede hacer esto. Entra con una de las cuentas de prueba: los datos se reinician cada hora.",
            tipo = "DEMO",
        })
        {
            StatusCode = StatusCodes.Status403Forbidden,
        };
    }
}
