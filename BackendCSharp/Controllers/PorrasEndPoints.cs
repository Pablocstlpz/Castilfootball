using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Backend_CSharp.Services;

namespace Backend_CSharp.Controllers;

[ApiController]
//ruta que tendrán en común todos los endpoints de este controlador
[Route("/api/porras")]
public class PorrasController : ControllerBase
{
    //acceso a la tabla "porras" de MongoDB a través del servicio MongoDbService
    private readonly IMongoCollection<Porra> _porras;
    //cliente de la API de fútbol para comprobar que el partido no ha empezado
    private readonly FootballDataService _football;
    private readonly ILogger<PorrasController> _logger;

    public PorrasController(MongoDbService mongo, FootballDataService football, ILogger<PorrasController> logger)
    {
        //le pedimos al servicio la tabla "porras" usando el modelo Porra
        _porras = mongo.GetCollection<Porra>("porras");
        _football = football;
        _logger = logger;
    }

    //COMPROBAR QUE EL PARTIDO ADMITE PRONÓSTICOS
    //la hora del partido se comprueba en el servidor: el frontend solo oculta el botón,
    //y eso no impide enviar la petición a mano cuando el partido ya ha empezado
    //devuelve null si el partido está abierto, o la respuesta de error si no lo está
    private async Task<IActionResult?> ComprobarPartidoAbiertoAsync(int partidoId)
    {
        EstadoPartido? partido;
        try
        {
            partido = await _football.ObtenerPartidoAsync(partidoId, HttpContext.RequestAborted);
        }
        catch (HttpRequestException ex)
        {
            //si la API externa falla no dejo pasar la porra sin comprobarla
            _logger.LogWarning(ex, "No se pudo consultar el partido {PartidoId}", partidoId);
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "No se ha podido comprobar el partido. Inténtalo de nuevo en unos minutos." });
        }

        if (partido == null)
        {
            return BadRequest(new { message = "El partido no existe.", tipo = "REFERENCIA_INVALIDA" });
        }

        if (!FootballDataService.AdmitePronosticos(partido, DateTime.UtcNow))
        {
            return UnprocessableEntity(new { message = "El partido ya ha empezado: no se admiten más pronósticos.", tipo = "PARTIDO_CERRADO" });
        }

        return null;
    }

    //CREAR PORRA
    //método POST - /api/porras
    [HttpPost]
    //este endpoint requiere autenticación, por lo que el token debe ser enviado en la cabecera Authorization
    [Authorize]
    //recibo el DTO PorraSend desde el cuerpo de la solicitud, que contiene los datos con los que el usuario quiere hacer la porra
    public async Task<IActionResult> Post([FromBody] PorraSend porraFrontend)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //VALIDACIÓN TOKEN
        //valido la variable usuarioId si es nula
        if (usuarioId == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //así que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACIÓN MODELO
        //valido que cumpla las validaciones del modelo
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        //VALIDAR SI YA HAY PORRA EN EL PARTIDO
        //guardo en la variable si hay una porra que...
        var porraExistente = await _porras.Find(p =>
            //tenga el mismo usuarioId
            p.UsuarioId == usuarioId &&
            //y el mismo partidoId
            p.PartidoId == porraFrontend.PartidoId
        ).FirstOrDefaultAsync();

        //compruebo si ya hay una porra
        if (porraExistente != null)
        {
            //si ya hay una porra para ese usuario y ese partido, no se puede crear otra, devuelvo un error
            return BadRequest(new { message = "Ya hay una porra creada para este partido" });
        }

        //compruebo que el partido existe y todavía no ha empezado
        var partidoCerrado = await ComprobarPartidoAbiertoAsync(porraFrontend.PartidoId);
        if (partidoCerrado != null)
        {
            return partidoCerrado;
        }

        //CREAR PORRA
        //creo una nueva porra
        var nuevaPorra = new Porra
        {
            //guardo los equipos en un objeto de clase equipos
            Equipos = new Equipos
            {
                //guardo el nombre y la url del escudo de cada equipo, que vienen del frontend
                Home = new EquipoInfo
                {
                    Nombre = porraFrontend.HomeTeam,
                    EscudoUrl = porraFrontend.ImagenHomeTeam
                },
                //guardo el nombre y la url del escudo de cada equipo, que vienen del frontend
                Away = new EquipoInfo
                {
                    Nombre = porraFrontend.AwayTeam,
                    EscudoUrl = porraFrontend.ImagenAwayTeam
                }
            },
            //guardo el id del partido, que viene del frontend
            PartidoId = porraFrontend.PartidoId,
            //guardo el id del usuario que hace la porra, que viene del token
            UsuarioId = usuarioId,
            //guardo los goles pronosticados para equipo Home, que vienen del frontend
            GolesHome = porraFrontend.GolesHome,
            //guardo los goles pronosticados para equipo Away, que vienen del frontend
            GolesAway = porraFrontend.GolesAway,
            //fecha en la que se hace la porra, que es la fecha actual en formato ISO
            FechaPorra = DateTime.UtcNow.ToString("o"),
            //si se ha procesado el resultado de la porra o no, al crearla siempre es false
            Procesada = false,
            //se calcula cuando se procesa la porra, al crearla siempre es 0
            PuntosGanados = 0
        };

        //guardo en la colección de porras de MongoDB la nueva porra creada
        await _porras.InsertOneAsync(nuevaPorra);

        //devuelvo un mensaje de éxito y la porra creada
        return Ok(new { message = "Pronóstico guardado correctamente", porra = nuevaPorra });
    }

    //ACTUALIZAR PORRA
    //método PUT - /api/porras/{id}
    [HttpPut("{id}")]
    //este endpoint requiere autenticación, por lo que el token debe ser enviado en la cabecera Authorization
    [Authorize]
    //recibo el id de la porra por URL y el DTO PorraSend desde el cuerpo de la solicitud, que contiene los datos actualizados de la porra
    public async Task<IActionResult> Put(string id, [FromBody] PorraSend porraActualizada)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //valido la variable usuarioId si es nula
        if (usuarioId == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //así que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACIÓN MODELO
        //valido que cumpla las validaciones del modelo
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        //busco la porra por su id para comprobar si existe y para validar la propiedad
        var existe = await _porras.Find(p => p.Id == id).FirstOrDefaultAsync();

        //si es nula (no existe)
        if (existe == null)
        {
            //devuelvo un error de no encontrado
            return NotFound(new { message = "Porra no encontrada." });
        }

        //VALIDACIÓN DE PROPIEDAD, solo el usuario que creó la porra puede actualizarla
        //si es de otro usuario respondo 404, igual que si no existiera, para no confirmar que existe
        if (existe.UsuarioId != usuarioId)
        {
            return NotFound(new { message = "Porra no encontrada." });
        }

        //el partido sale de la porra guardada, no del cuerpo: no se puede cambiar de partido
        var partidoCerrado = await ComprobarPartidoAbiertoAsync(existe.PartidoId);
        if (partidoCerrado != null)
        {
            return partidoCerrado;
        }

        //si la porra existe y el usuario es el propietario, actualizo los campos de goles y equipos con los datos del DTO recibido
        //podría solo actualizar los goles ya que siempre serán los mismos equipos por el id
        //pero hay algunos equipos en otras ligas que no tienen escudos o se les cambia
        var update = Builders<Porra>.Update
            //actualizo los goles pronosticados para equipo Home, que vienen del frontend
            .Set(p => p.GolesHome, porraActualizada.GolesHome)
            //actualizo los goles pronosticados para equipo Away, que vienen del frontend
            .Set(p => p.GolesAway, porraActualizada.GolesAway)
            //actualizo el nombre y la url del escudo de cada equipo, que vienen del frontend
            .Set(p => p.Equipos, new Equipos
            {
                //actualizo el nombre y la url del escudo de HOME, que vienen del frontend
                Home = new EquipoInfo
                {
                    Nombre = porraActualizada.HomeTeam,
                    EscudoUrl = porraActualizada.ImagenHomeTeam
                },
                //actualizo el nombre y la url del escudo de AWAY, que vienen del frontend
                Away = new EquipoInfo
                {
                    Nombre = porraActualizada.AwayTeam,
                    EscudoUrl = porraActualizada.ImagenAwayTeam
                }
            })
            //actualizo la fecha de la porra a la fecha actual en formato ISO
            .Set(p => p.FechaPorra, DateTime.UtcNow.ToString("o"));

        //ejecuto la actualización en MongoDB buscando la porra por su id
        var resultado = await _porras.UpdateOneAsync(p => p.Id == id, update);

        //si el resultado de la actualización no modificó ningún documento
        if (resultado.ModifiedCount == 0)
        {
            //devuelvo un error de mala solicitud
            return BadRequest(new { message = "No se pudo actualizar el pronóstico." });
        }

        //si se actualizó correctamente, devuelvo un mensaje de éxito
        return Ok(new { message = "Pronóstico actualizado con éxito" });
    }

    //OBTENER PORRA POR USUARIO Y PARTIDO
    //método GET - /api/porras/partido/{partidoId}/usuario/{usuarioId}
    [HttpGet("partido/{partidoId}/usuario/{usuarioId}")]
    //este endpoint requiere autenticación, por lo que el token debe ser enviado en la cabecera Authorization
    [Authorize]
    //recibo el id del partido y el id del usuario por URL para buscar la porra de ese usuario en ese partido
    public async Task<ActionResult<Porra>> GetPorraUsuarioPartido(int partidoId, string usuarioId)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var usuarioIdToken = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //valido la variable usuarioId si es nula
        if (usuarioIdToken == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //así que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACIÓN DE PROPIEDAD, solo el usuario que creó la porra puede actualizarla
        //compruebo el id del token con el de la porra
        if (usuarioIdToken != usuarioId)
        {
            //si no coinciden respondo 404: Forbid("texto") toma el texto como esquema de autenticación y acaba en 500
            return NotFound(new { message = "Porra no encontrada." });
        }

        //busco la porra que tenga el mismo
        var porra = await _porras.Find(p =>
            //id de partido
            p.PartidoId == partidoId &&
            //id de usuario
            p.UsuarioId == usuarioId
        ).FirstOrDefaultAsync();

        //si la porra es null (no hay)
        if (porra == null)
        {
            //devuelvo un error de no encontrado
            return NotFound(new { message = "El usuario no ha apostado en este partido todavía." });
        }

        //si la porra existe y el usuario es el propietario, devuelvo la porra
        return Ok(porra);
    }

    //OBTENER TODAS LAS PORRAS DE UN USUARIO
    //método GET - /api/porras/usuario/{usuarioId}
    [HttpGet("usuario/{usuarioId}")]
    //este endpoint requiere autenticación, por lo que el token debe ser enviado en la cabecera Authorization
    [Authorize]
    //recibo el id del usuario por URL para buscar todas las porras de ese usuario
    public async Task<ActionResult<List<Porra>>> GetPorrasPorUsuario(string usuarioId)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var usuarioIdToken = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //valido la variable usuarioId si es nula
        if (usuarioIdToken == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //así que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACIÓN DE PROPIEDAD, solo el usuario que creó la porra puede actualizarla
        //compruebo el id del token con el de la porra
        if (usuarioIdToken != usuarioId)
        {
            //si no coinciden respondo 404: Forbid("texto") toma el texto como esquema de autenticación y acaba en 500
            return NotFound(new { message = "Historial no encontrado." });
        }

        //busco las porras de este usuario en orden descendente
        var porras = await _porras.Find(p => p.UsuarioId == usuarioId)
            .SortByDescending(p => p.FechaPorra)
            .ToListAsync();

        //devuelvo las porras, si no hay se devuelve una lista vacía
        return Ok(porras);
    }
}

