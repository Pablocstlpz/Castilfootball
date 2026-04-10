using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;

namespace Backend_CSharp.Controllers;

//ARREGLAR QUE CUANDO ALUIEN TENGA UNA NUEVA FOTO SE CARGUE EN EL CHAT Y NO LA VIEJA CON BUSQUEDA POR ID 

[ApiController]
[Route("/api/mensajes")] // La ruta base será: /api/mensajes
public class MensajesController : ControllerBase
{
    private readonly IMongoCollection<Mensaje> _mensajes;

    public MensajesController(MongoDbService mongo)
    {
        // le pedimos al servicio la tabla "mensajes" usando el modelo Mensaje
        _mensajes = mongo.GetCollection<Mensaje>("mensajes");
    }

    // 1. OBTENER TODOS LOS MENSAJES DE UN PARTIDO
    // la ruta para acceder sera /api/mensajes/partido/{partidoId} con metodo GET
    [HttpGet("partido/{partidoId}")]
    public async Task<ActionResult<List<Mensaje>>> GetMensajesPorPartido(int partidoId)
    {
        // recojo todos los mensajes que pertenezcan a este partido
        var mensajes = await _mensajes.Find(m => m.PartidoId == partidoId).ToListAsync();

        // si no hay mensajes, devuelvo un array vacío (es mejor que NotFound para que Angular no dé error rojo)
        if (mensajes.Count == 0) return Ok(new List<Mensaje>());

        // si hay mensajes, los devuelvo
        return Ok(mensajes);
    }

    // 2. AÑADIR UN COMENTARIO
    // la ruta para acceder sera /api/mensajes con metodo POST
    [HttpPost]
    public async Task<IActionResult> Post(Mensaje nuevoMensaje)
    {
        // valido que cumpla las validaciones del modelo
        if (!ModelState.IsValid) return BadRequest(ModelState);

        // Inicializamos los contadores y fechas por seguridad (no nos fiamos de lo que mande el frontend)
        nuevoMensaje.Fecha = DateTime.UtcNow.ToString("o");

        // inserto el nuevo mensaje en la base de datos
        await _mensajes.InsertOneAsync(nuevoMensaje);

        // devuelvo un mensaje de éxito y el objeto creado
        return Ok(new { message = "Comentario añadido correctamente", mensaje = nuevoMensaje });
    }

}