using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Backend_CSharp.Controllers;

//ARREGLAR QUE CUANDO ALUIEN TENGA UNA NUEVA FOTO SE CARGUE EN EL CHAT Y NO LA VIEJA CON BUSQUEDA POR ID 

[ApiController]
[Route("/api/mensajes")] // La ruta base ser�: /api/mensajes
public class MensajesController : ControllerBase
{
    //acceso a la tabla "mensajes" de MongoDB a trav�s del servicio MongoDbService
    private readonly IMongoCollection<Mensaje> _mensajes;

    //acceso a la tabla "usuarios" de MongoDB a trav�s del servicio MongoDbService
    private readonly IMongoCollection<Usuario> _usuarios;

    public MensajesController(MongoDbService mongo)
    {
        // le pedimos al servicio la tabla "mensajes" usando el modelo Mensaje
        _mensajes = mongo.GetCollection<Mensaje>("mensajes");
        // le pedimos al servicio la tabla "usuarios" para poder obtener datos actualizados del perfil
        _usuarios = mongo.GetCollection<Usuario>("usuarios");
    }

    // 1. OBTENER TODOS LOS MENSAJES DE UN PARTIDO
    // la ruta para acceder sera /api/mensajes/partido/{partidoId} con metodo GET
    [HttpGet("partido/{partidoId}")]
    public async Task<ActionResult<List<Mensaje>>> GetMensajesPorPartido(int partidoId)
    {
        // recojo todos los mensajes del partido ya ordenados por fecha
        var mensajes = await _mensajes.Find(m => m.PartidoId == partidoId)
            .SortBy(m => m.Fecha)
            .ToListAsync();

        // si no hay mensajes, devuelvo un array vac�o (es mejor que NotFound para que Angular no d� error rojo)
        if (mensajes.Count == 0) return Ok(new List<Mensaje>());

        // obtengo ids de usuario �nicos para evitar una consulta por cada mensaje (N+1)
        var usuarioIds = mensajes
            .Select(m => m.UsuarioId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        var usuarios = await _usuarios
            .Find(Builders<Usuario>.Filter.In(u => u.Id, usuarioIds))
            .ToListAsync();

        var usuariosPorId = usuarios
            .Where(u => !string.IsNullOrWhiteSpace(u.Id))
            .ToDictionary(u => u.Id!, u => u);

        // y les a�ado el nombre de usuario e imagen de perfil a cada mensaje (para no tener que hacer una consulta extra en Angular)
        foreach (var mensaje in mensajes)
        {
            // uso el diccionario en memoria para asignar datos del usuario
            if (usuariosPorId.TryGetValue(mensaje.UsuarioId, out var usuario))
            {
                // si encuentro el usuario, le asigno su nombre e imagen al mensaje
                mensaje.NombreUsuario = usuario.Nombre;
                mensaje.ImagenPerfil = usuario.ImagenPerfil;
            }
        }

        // si hay mensajes, los devuelvo
        return Ok(mensajes);
    }

    // 2. A�ADIR UN COMENTARIO
    // la ruta para acceder sera /api/mensajes con metodo POST
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Post([FromBody] MensajeSend frontendMensaje)
    {
        //recojo en una variable el id del usuario que viene en el token (gracias al [Authorize] y
        //a la configuraci�n de autenticaci�n, el token ya ha sido validado y el usuario identificado,
        //por lo que podemos acceder a sus claims)
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

      //VALIDACIONES
        //VALIDACION TOKEN
        //valido la variable userId
        if (userId == null)
        {
            //si es null es que el token no es v�lido o no tiene el claim "id"
            //a si que devuelvo un error de autorizaci�n
            return Unauthorized(new { message = "Token inv�lido" });
        }

        //VALIDACION MODELO
        // valido que cumpla las validaciones del modelo
        if (!ModelState.IsValid){
            return BadRequest(ModelState);
        }

        //valido texto tras trim para evitar mensajes vacíos o solo espacios
        var textoMensaje = frontendMensaje.Texto?.Trim();
        if (string.IsNullOrWhiteSpace(textoMensaje))
        {
            return BadRequest(new { message = "El mensaje no puede estar vacío." });
        }

        //valido longitud final del texto que realmente se va a guardar
        if (textoMensaje.Length > 500)
        {
            return BadRequest(new { message = "El mensaje no puede exceder 500 caracteres." });
        }

        //CREAR MENSAJE
        //creo un nuevo objeto Mensaje con los datos recibidos y el userId del token
        var nuevoMensaje = new Mensaje
        {
            PartidoId = frontendMensaje.PartidoId,
            UsuarioId = userId,
            //guardo texto crudo: Angular ya escapa por interpolación en la vista
            Texto = textoMensaje,
            Fecha = DateTime.UtcNow
        };

        // inserto el nuevo mensaje en la base de datos
        await _mensajes.InsertOneAsync(nuevoMensaje);

        // devuelvo un mensaje de �xito y el objeto creado
        return Ok(new { message = "Comentario a�adido correctamente"});
    }

}
