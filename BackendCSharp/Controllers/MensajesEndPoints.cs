using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Backend_CSharp.Controllers;

[ApiController]
//ruta que tendran en comun todos los endpoints de este controlador
[Route("/api/mensajes")]
public class MensajesController : ControllerBase
{
    //acceso a la tabla "mensajes" de MongoDB a traves del servicio MongoDbService
    private readonly IMongoCollection<Mensaje> _mensajes;

    //acceso a la tabla "usuarios" de MongoDB a traves del servicio MongoDbService
    private readonly IMongoCollection<Usuario> _usuarios;

    public MensajesController(MongoDbService mongo)
    {
        //le pido al servicio la tabla "mensajes" usando el modelo Mensaje
        _mensajes = mongo.GetCollection<Mensaje>("mensajes");
        //le pido al servicio la tabla "usuarios" usando el modelo Usuario
        _usuarios = mongo.GetCollection<Usuario>("usuarios");
    }

    //OBTENER LOS MENSAJES DE UN PARTIDO
    //metodo GET - api/mensajes/partido/{partidoId}
    //defino como acabara la ruta con "partido/{partidoId}" para diferenciarlo del metodo que obtiene un mensaje especifico
    [HttpGet("partido/{partidoId}")]
    //devuelvo una lista de mensajes que se corresponden con el partidoId recibido por ruta
    public async Task<ActionResult<List<Mensaje>>> GetMensajesPorPartido(int partidoId)
    {
        //recojo todos los mensajes del partido buscando por partidoId
        var mensajes = await _mensajes.Find(m => m.PartidoId == partidoId)
            //ordeno por fecha
            .SortBy(m => m.Fecha)
            //convierto a lista
            .ToListAsync();

        //si no hay mensajes, devuelvo un array vacio para que directamente no salga nada
        if (mensajes.Count == 0) return Ok(new List<Mensaje>());

        //guardo los id de los usuarios de esa array de mensajes
        var usuarioIds = mensajes
            //selecciono el campo UsuarioId de cada mensaje
            .Select(m => m.UsuarioId)
            //filtro para quedarme solo con los id que no sean nulos o vacios o espacios
            .Where(id => !string.IsNullOrWhiteSpace(id))
            //quito los id repetidos para optimizar la consulta a usuarios
            .Distinct()
            //convierto a lista para usarla en la consulta a usuarios
            .ToList();

        //guardo los usuarios de los mensajes por su id
        var usuarios = await _usuarios
            .Find(Builders<Usuario>.Filter.In(u => u.Id, usuarioIds))
            .ToListAsync();

        //creo un diccionario en memoria para acceder a los usuarios por su id de forma rápida
        var usuariosPorId = usuarios
            .Where(u => !string.IsNullOrWhiteSpace(u.Id))
            .ToDictionary(u => u.Id!, u => u);

        //les añado el nombre de usuario e imagen de perfil a cada mensaje
        foreach (var mensaje in mensajes)
        {
            //uso el diccionario en memoria para asignar datos del usuario
            if (usuariosPorId.TryGetValue(mensaje.UsuarioId, out var usuario))
            {
                //si encuentro el usuario, le asigno su nombre
                mensaje.NombreUsuario = usuario.Nombre;
                //y su imagen de perfil
                mensaje.ImagenPerfil = usuario.ImagenPerfil;
            }
        }

        //devuelvo los mensajes
        return Ok(mensajes);
    }

    //CREAR COMENTARIO
    //metodo POST - api/mensajes
    [HttpPost]
    //este endpoint requiere autenticacion, por lo que el token debe ser enviado en la cabecera Authorization
    [Authorize]
    //recibo un DTO con el texto del mensaje y el id del partido al que se refiere
    public async Task<IActionResult> Post([FromBody] MensajeSend frontendMensaje)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

      //VALIDACIONES
        //VALIDACION TOKEN
        //valido la variable userId si es nula
        if (userId == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //a si que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACION MODELO
        //valido que cumpla las validaciones del modelo
        if (!ModelState.IsValid){
            return BadRequest(ModelState);
        }

        //valido texto tras trim para evitar mensajes vacíos o solo espacios
        var textoMensaje = frontendMensaje.Texto?.Trim();
        if (string.IsNullOrWhiteSpace(textoMensaje))
        {
            //si el texto es nulo, vacío o solo espacios, devuelvo un error de validación
            return BadRequest(new { message = "El mensaje no puede estar vacío." });
        }

        //valido longitud final del texto que realmente se va a guardar
        if (textoMensaje.Length > 500)
        {
            //si el texto excede los 500 caracteres, devuelvo un error de validación
            return BadRequest(new { message = "El mensaje no puede exceder 500 caracteres." });
        }

        //CREAR MENSAJE
        //creo un nuevo objeto Mensaje con los datos recibidos y el userId del token
        var nuevoMensaje = new Mensaje
        {
            //id del partido recibido por el frontend
            PartidoId = frontendMensaje.PartidoId,
            //id del usuario obtenido del token
            UsuarioId = userId,
            //guardo texto crudo: Angular ya escapa por interpolación en la vista
            Texto = textoMensaje,
            //la fecha se asigna al crear el mensaje, no la envía el frontend
            Fecha = DateTime.UtcNow
        };

        //inserto el nuevo mensaje en la coleccion de mensajes de MongoDB
        await _mensajes.InsertOneAsync(nuevoMensaje);

        //devuelvo un mensaje de éxito
        return Ok(new { message = "Comentario a�adido correctamente"});
    }

}
