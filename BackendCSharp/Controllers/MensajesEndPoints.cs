using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Backend_CSharp.Controllers;

[ApiController]
//ruta que tendrán en común todos los endpoints de este controlador
[Route("/api/mensajes")]
public class MensajesController : ControllerBase
{
    private readonly IMongoCollection<Mensaje> _mensajes;

    private readonly IMongoCollection<Usuario> _usuarios;

    public MensajesController(MongoDbService mongo)
    {
        _mensajes = mongo.GetCollection<Mensaje>("mensajes");
        _usuarios = mongo.GetCollection<Usuario>("usuarios");
    }

    //OBTENER LOS MENSAJES DE UN PARTIDO
    //método GET - api/mensajes/partido/{partidoId}
    [HttpGet("partido/{partidoId}")]
    //devuelvo una lista de mensajes que se corresponden con el partidoId recibido por ruta
    public async Task<ActionResult<List<Mensaje>>> GetMensajesPorPartido(int partidoId)
    {
        var mensajes = await _mensajes.Find(m => m.PartidoId == partidoId)
            .SortBy(m => m.Fecha)
            .ToListAsync();

        //si no hay mensajes, devuelvo un array vacío para que directamente no salga nada
        if (mensajes.Count == 0) return Ok(new List<Mensaje>());

        //guardo los id de los usuarios de ese array de mensajes
        var usuarioIds = mensajes
            .Select(m => m.UsuarioId)
            //filtro para quedarme solo con los id que no sean nulos o vacíos o espacios
            .Where(id => !string.IsNullOrWhiteSpace(id))
            //quito los id repetidos para optimizar la consulta a usuarios
            .Distinct()
            .ToList();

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
            if (usuariosPorId.TryGetValue(mensaje.UsuarioId, out var usuario))
            {
                mensaje.NombreUsuario = usuario.Nombre;
                mensaje.ImagenPerfil = usuario.ImagenPerfil;
            }
        }

        return Ok(mensajes);
    }

    //CREAR COMENTARIO
    //método POST - api/mensajes
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Post([FromBody] MensajeSend frontendMensaje)
    {
        //guardo en la variable userId el primer claim que tenga el tipo NameIdentifier,
        //que es el claim que se asigna al generar el token con el id del usuario
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

      //VALIDACIONES
        //VALIDACIÓN TOKEN
        if (userId == null)
        {
            //si es null es que el token no es válido o no tiene el claim "id"
            //así que devuelvo un error de autorización
            return Unauthorized(new { message = "Token inválido" });
        }

        //VALIDACIÓN MODELO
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
        var nuevoMensaje = new Mensaje
        {
            PartidoId = frontendMensaje.PartidoId,
            //id del usuario obtenido del token
            UsuarioId = userId,
            //guardo texto crudo: Angular ya escapa por interpolación en la vista
            Texto = textoMensaje,
            //la fecha se asigna al crear el mensaje, no la envía el frontend
            Fecha = DateTime.UtcNow
        };

        await _mensajes.InsertOneAsync(nuevoMensaje);

        return Ok(new { message = "Comentario a�adido correctamente"});
    }

}
