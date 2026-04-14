using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Backend_CSharp.Controllers;

[ApiController]
//ruta que tendran en comun todos los endpoints de este controlador
[Route("/api/porras")]
public class PorrasController : ControllerBase
{
    //acceso a la tabla "porras" de MongoDB a traves del servicio MongoDbService
    private readonly IMongoCollection<Porra> _porras;

    public PorrasController(MongoDbService mongo)
    {
        //le pedimos al servicio la tabla "porras" usando el modelo Porra
        _porras = mongo.GetCollection<Porra>("porras");
    }

    //CREAR PORRA
    //metodo POST - /api/porras
    [HttpPost]
    //este endpoint requiere autenticacion, por lo que el token debe ser enviado en la cabecera Authorization
    [Authorize]
    //recibo el DTO PorraSend desde el cuerpo de la solicitud, que contiene los datos que el usuario quiere hacer la porra
    public async Task<IActionResult> Post([FromBody] PorraSend porraFrontend)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //VALIDACION TOKEN
        //valido la variable usuarioId si es nula
        if (usuarioId == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //a si que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACION MODELO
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
            return BadRequest(new { error = "Ya hay una porra creada para este partido" });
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

        //guardo en la coleccion de porras de MongoDB la nueva porra creada
        await _porras.InsertOneAsync(nuevaPorra);

        //devuelvo un mensaje de éxito y la porra creada
        return Ok(new { message = "Pronóstico guardado correctamente", porra = nuevaPorra });
    }

    //ACTUALIZAR PORRA
    //metodo PUT - /api/porras/{id}
    [HttpPut("{id}")]
    //este endpoint requiere autenticacion, por lo que el token debe ser enviado en la cabecera Authorization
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
            //a si que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACION MODELO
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
            return NotFound(new { error = "Porra no encontrada." });
        }

        //VALIDACION DE PROPIEDAD, solo el usuario que creó la porra puede actualizarla
        //compruebo el id del token con el de la porra
        if (existe.UsuarioId != usuarioId)
        {
            //si no coinciden, devuelvo un error de prohibido
            return Forbid("No puedes actualizar la porra de otro usuario");
        }

        //si la porra existe y el usuario es el propietario, actualizo los campos de goles y equipos con los datos del DTO recibido
        //podria solo actualizar los goles ya que siempre seran los mismos equipos por el id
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
            return BadRequest(new { error = "No se pudo actualizar el pronóstico." });
        }

        //si se actualizó correctamente, devuelvo un mensaje de éxito
        return Ok(new { message = "Pronóstico actualizado con éxito" });
    }

    //OBTENER PORRA POR USUARIO Y PARTIDO
    //metodo GET - /api/porras/partido/{partidoId}/usuario/{usuarioId}
    [HttpGet("partido/{partidoId}/usuario/{usuarioId}")]
    //este endpoint requiere autenticacion, por lo que el token debe ser enviado en la cabecera Authorization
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
            //a si que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACION DE PROPIEDAD, solo el usuario que creó la porra puede actualizarla
        //compruebo el id del token con el de la porra
        if (usuarioIdToken != usuarioId)
        {
            //si no coinciden, devuelvo un error de prohibido
            return Forbid("No puedes ver porras de otro usuario");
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
            return NotFound(new { message = "El usuario no tiene porra en este partido todavía." });
        }

        //si la porra existe y el usuario es el propietario, devuelvo la porra
        return Ok(porra);
    }

    //OBTENER TODAS LAS PORRAS DE UN USUARIO
    //metodo GET - /api/porras/usuario/{usuarioId}
    [HttpGet("usuario/{usuarioId}")]
    //este endpoint requiere autenticacion, por lo que el token debe ser enviado en la cabecera Authorization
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
            //a si que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACION DE PROPIEDAD, solo el usuario que creó la porra puede actualizarla
        //compruebo el id del token con el de la porra
        if (usuarioIdToken != usuarioId)
        {
            //si no coinciden, devuelvo un error de prohibido
            return Forbid("No puedes ver el historial de porras de otro usuario");
        }

        //busco las porras de este usuario en orden descendente
        var porras = await _porras.Find(p => p.UsuarioId == usuarioId)
            .SortByDescending(p => p.FechaPorra)
            .ToListAsync();

        //devuelvo las porras, si no hay se devuelve una lista vacia
        return Ok(porras);
    }
}

