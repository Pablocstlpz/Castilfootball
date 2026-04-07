using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;

namespace Backend_CSharp.Controllers;

[ApiController]
[Route("/api/porras")] // La ruta base será: /api/porras
public class PorrasController : ControllerBase
{
    private readonly IMongoCollection<Porra> _porras;

    public PorrasController(MongoDbService mongo)
    {
        // Conectamos con la colección "Porras" de MongoDB
        _porras = mongo.GetCollection<Porra>("porras");
    }

    // 0. OBTENER TODAS LAS PORRAS
    // GET: /api/porras
    [HttpGet]
    public async Task<ActionResult<List<Porra>>> GetAll()
    {
        var porras = await _porras.Find(_ => true).ToListAsync();

        if (porras.Count == 0) return NotFound("No hay porras registradas");

        return Ok(porras);
    }

    // 1. CREAR UNA PORRA (Hacer una apuesta)
    // POST: /api/porras
    [HttpPost]
    public async Task<IActionResult> Post(Porra nuevaPorra)
    {
        if (DateTime.UtcNow >= nuevaPorra.FechaPartido.ToUniversalTime())
        {
            return BadRequest(new { error = "Demasiado tarde, el partido ya ha empezado." });
        }

        // Validamos que los datos (goles, IDs) sean correctos según el modelo
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        // VALIDACIÓN CLAVE: Un usuario solo puede tener UNA porra por partido
        var porraExistente = await _porras.Find(p =>
            p.UsuarioId == nuevaPorra.UsuarioId &&
            p.PartidoId == nuevaPorra.PartidoId
        ).FirstOrDefaultAsync();

        if (porraExistente != null)
        {
            return BadRequest(new { error = "Ya has registrado un pronóstico para este partido. Usa la opción de actualizar." });
        }

        // Asignamos la fecha actual en el servidor por seguridad
        nuevaPorra.FechaPorra = DateTime.UtcNow.ToString("o"); // Formato ISO 8601
        nuevaPorra.Procesada = false;
        nuevaPorra.PuntosGanados = 0;

        // Guardamos en la base de datos
        await _porras.InsertOneAsync(nuevaPorra);

        return Ok(new { message = "Pronóstico guardado correctamente", porra = nuevaPorra });
    }

    // 2. ACTUALIZAR UNA PORRA (Si se arrepiente antes del partido)
    // PUT: /api/porras/{id}
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(string id, [FromBody] Porra porraActualizada)
    {
        var existe = await _porras.Find(p => p.Id == id).FirstOrDefaultAsync();

        if (existe == null)
        {
            return NotFound(new { error = "Porra no encontrada." });
        }

        // Opcional: Aquí podrías validar si el partido ya ha empezado consultando la API
        // if (partidoYaEmpezo) return BadRequest("El partido ya ha comenzado");

        var update = Builders<Porra>.Update
            .Set(p => p.GolesHome, porraActualizada.GolesHome)
            .Set(p => p.GolesAway, porraActualizada.GolesAway)
            .Set(p => p.FechaPorra, DateTime.UtcNow.ToString("o")); // Actualizamos la fecha de modificación

        var resultado = await _porras.UpdateOneAsync(p => p.Id == id, update);

        if (resultado.ModifiedCount == 0) return BadRequest(new { error = "No se pudo actualizar el pronóstico." });

        return Ok(new { message = "Pronóstico actualizado con éxito" });
    }

    // 3. OBTENER LA PORRA DE UN USUARIO PARA UN PARTIDO CONCRETO
    // GET: /api/porras/partido/{partidoId}/usuario/{usuarioId}
    // Útil para que Angular sepa si debe mostrar los botones de "+" y "-" o el resultado que ya apostó
    [HttpGet("partido/{partidoId}/usuario/{usuarioId}")]
    public async Task<ActionResult<Porra>> GetPorraUsuarioPartido(int partidoId, string usuarioId)
    {
        var porra = await _porras.Find(p =>
            p.PartidoId == partidoId &&
            p.UsuarioId == usuarioId
        ).FirstOrDefaultAsync();

        if (porra == null)
        {
            return NotFound(new { message = "El usuario no ha apostado en este partido." });
        }

        return Ok(porra);
    }

    // 4. OBTENER TODAS LAS PORRAS DE UN PARTIDO (Para estadísticas de la comunidad)
    // GET: /api/porras/partido/{partidoId}
    [HttpGet("partido/{partidoId}")]
    public async Task<ActionResult<List<Porra>>> GetPorrasPorPartido(int partidoId)
    {
        var porras = await _porras.Find(p => p.PartidoId == partidoId).ToListAsync();

        return Ok(porras);
    }

    // 5. OBTENER EL HISTORIAL DE PORRAS DE UN USUARIO (Para su perfil)
    // GET: /api/porras/usuario/{usuarioId}
    [HttpGet("usuario/{usuarioId}")]
    public async Task<ActionResult<List<Porra>>> GetPorrasPorUsuario(string usuarioId)
    {
        // Buscamos las porras y las ordenamos por fecha de apuesta (las más recientes primero)
        var porras = await _porras.Find(p => p.UsuarioId == usuarioId)
            .SortByDescending(p => p.FechaPorra)
            .ToListAsync();

        return Ok(porras);
    }
}

