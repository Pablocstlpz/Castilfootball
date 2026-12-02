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
    private readonly IMongoCollection<Porra> _porras;
    //cliente de la API de fútbol para comprobar que el partido no ha empezado
    private readonly FootballDataService _football;
    private readonly ILogger<PorrasController> _logger;

    public PorrasController(MongoDbService mongo, FootballDataService football, ILogger<PorrasController> logger)
    {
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
    [Authorize]
    public async Task<IActionResult> Post([FromBody] PorraSend porraFrontend)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //VALIDACIÓN TOKEN
        if (usuarioId == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //así que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACIÓN MODELO
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        //VALIDAR SI YA HAY PORRA EN EL PARTIDO
        var porraExistente = await _porras.Find(p =>
            p.UsuarioId == usuarioId &&
            p.PartidoId == porraFrontend.PartidoId
        ).FirstOrDefaultAsync();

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
        var nuevaPorra = new Porra
        {
            Equipos = new Equipos
            {
                Home = new EquipoInfo
                {
                    Nombre = porraFrontend.HomeTeam,
                    EscudoUrl = porraFrontend.ImagenHomeTeam
                },
                Away = new EquipoInfo
                {
                    Nombre = porraFrontend.AwayTeam,
                    EscudoUrl = porraFrontend.ImagenAwayTeam
                }
            },
            PartidoId = porraFrontend.PartidoId,
            //guardo el id del usuario que hace la porra, que viene del token
            UsuarioId = usuarioId,
            GolesHome = porraFrontend.GolesHome,
            GolesAway = porraFrontend.GolesAway,
            FechaPorra = DateTime.UtcNow.ToString("o"),
            //si se ha procesado el resultado de la porra o no, al crearla siempre es false
            Procesada = false,
            //se calcula cuando se procesa la porra, al crearla siempre es 0
            PuntosGanados = 0
        };

        await _porras.InsertOneAsync(nuevaPorra);

        return Ok(new { message = "Pronóstico guardado correctamente", porra = nuevaPorra });
    }

    //ACTUALIZAR PORRA
    //método PUT - /api/porras/{id}
    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> Put(string id, [FromBody] PorraSend porraActualizada)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (usuarioId == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //así que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACIÓN MODELO
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var existe = await _porras.Find(p => p.Id == id).FirstOrDefaultAsync();

        if (existe == null)
        {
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
            .Set(p => p.GolesHome, porraActualizada.GolesHome)
            .Set(p => p.GolesAway, porraActualizada.GolesAway)
            .Set(p => p.Equipos, new Equipos
            {
                Home = new EquipoInfo
                {
                    Nombre = porraActualizada.HomeTeam,
                    EscudoUrl = porraActualizada.ImagenHomeTeam
                },
                Away = new EquipoInfo
                {
                    Nombre = porraActualizada.AwayTeam,
                    EscudoUrl = porraActualizada.ImagenAwayTeam
                }
            })
            .Set(p => p.FechaPorra, DateTime.UtcNow.ToString("o"));

        var resultado = await _porras.UpdateOneAsync(p => p.Id == id, update);

        if (resultado.ModifiedCount == 0)
        {
            return BadRequest(new { message = "No se pudo actualizar el pronóstico." });
        }

        return Ok(new { message = "Pronóstico actualizado con éxito" });
    }

    //OBTENER PORRA POR USUARIO Y PARTIDO
    //método GET - /api/porras/partido/{partidoId}/usuario/{usuarioId}
    [HttpGet("partido/{partidoId}/usuario/{usuarioId}")]
    [Authorize]
    public async Task<ActionResult<Porra>> GetPorraUsuarioPartido(int partidoId, string usuarioId)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var usuarioIdToken = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (usuarioIdToken == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //así que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACIÓN DE PROPIEDAD: cada usuario solo puede consultar sus propias porras
        if (usuarioIdToken != usuarioId)
        {
            //si no coinciden respondo 404: Forbid("texto") toma el texto como esquema de autenticación y acaba en 500
            return NotFound(new { message = "Porra no encontrada." });
        }

        var porra = await _porras.Find(p =>
            p.PartidoId == partidoId &&
            p.UsuarioId == usuarioId
        ).FirstOrDefaultAsync();

        if (porra == null)
        {
            return NotFound(new { message = "El usuario no ha apostado en este partido todavía." });
        }

        return Ok(porra);
    }

    //OBTENER TODAS LAS PORRAS DE UN USUARIO
    //método GET - /api/porras/usuario/{usuarioId}
    [HttpGet("usuario/{usuarioId}")]
    [Authorize]
    public async Task<ActionResult<List<Porra>>> GetPorrasPorUsuario(string usuarioId)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var usuarioIdToken = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (usuarioIdToken == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //así que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACIÓN DE PROPIEDAD: cada usuario solo puede consultar sus propias porras
        if (usuarioIdToken != usuarioId)
        {
            //si no coinciden respondo 404: Forbid("texto") toma el texto como esquema de autenticación y acaba en 500
            return NotFound(new { message = "Historial no encontrado." });
        }

        var porras = await _porras.Find(p => p.UsuarioId == usuarioId)
            .SortByDescending(p => p.FechaPorra)
            .ToListAsync();

        return Ok(porras);
    }
}

