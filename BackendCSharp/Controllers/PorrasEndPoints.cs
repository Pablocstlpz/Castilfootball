using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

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

    // 1. CREAR UNA PORRA (Hacer una apuesta)
    // POST: /api/porras
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Post([FromBody] PorraSend porraFrontend)
    {
        // Extraer el UsuarioId del token JWT (seguro, no viene del frontend)
        var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        // VALIDACION TOKEN
        if (usuarioId == null)
        {
            return Unauthorized(new { message = "Token inválido" });
        }

        // VALIDACION MODELO
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        // VALIDACION: El partido no debe haber empezado
        // TODO: Consultar la API de football-data para validar la fecha real del partido
        // Por ahora no tenemos forma de validar esto desde el PartidoId
        // (Se puede implementar agregando una colección de "Partidos" en MongoDB o consultando la API externa)

        // VALIDACION CLAVE: Un usuario solo puede tener UNA porra por partido
        var porraExistente = await _porras.Find(p =>
            p.UsuarioId == usuarioId &&
            p.PartidoId == porraFrontend.PartidoId
        ).FirstOrDefaultAsync();

        if (porraExistente != null)
        {
            return BadRequest(new { error = "Ya hay una porra creada para este partido" });
        }

        //Consultar api para obtener los nombres de los equipos
        //(opcional, pero mejora la experiencia del usuario)
        //y fecha



        // CREAR PORRA CON DATOS SEGUROS
        // El backend asigna los datos sensibles, el frontend solo proporciona PartidoId, GolesHome, GolesAway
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
            UsuarioId = usuarioId,  // Viene del token, no del frontend
            GolesHome = porraFrontend.GolesHome,
            GolesAway = porraFrontend.GolesAway,
            FechaPorra = DateTime.UtcNow.ToString("o"),  // Fecha actual en servidor
            Procesada = false,  // El sistema marca como procesada después del partido
            PuntosGanados = 0   // Se calcula automáticamente después del partido
        };

        // Guardamos en la base de datos
        await _porras.InsertOneAsync(nuevaPorra);

        return Ok(new { message = "Pronóstico guardado correctamente", porra = nuevaPorra });
    }

    // 2. ACTUALIZAR UNA PORRA (Si se arrepiente antes del partido)
    // PUT: /api/porras/{id}
    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> Put(string id, [FromBody] PorraSend porraActualizada)
    {
        // Extraer el UsuarioId del token para validar que es el dueño
        var usuarioId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (usuarioId == null)
        {
            return Unauthorized(new { message = "Token inválido" });
        }

        // VALIDACION MODELO
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var existe = await _porras.Find(p => p.Id == id).FirstOrDefaultAsync();

        if (existe == null)
        {
            return NotFound(new { error = "Porra no encontrada." });
        }

        // VALIDACION DE PROPIEDAD: Solo el usuario que creó la porra puede actualizarla
        if (existe.UsuarioId != usuarioId)
        {
            return Forbid("No puedes actualizar la porra de otro usuario");
        }

        // Opcional: Aquí podrías validar si el partido ya ha empezado consultando la API
        // if (partidoYaEmpezo) return BadRequest("El partido ya ha comenzado");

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
            .Set(p => p.FechaPorra, DateTime.UtcNow.ToString("o")); // Actualizamos la fecha de modificación

        var resultado = await _porras.UpdateOneAsync(p => p.Id == id, update);

        if (resultado.ModifiedCount == 0)
        {
            return BadRequest(new { error = "No se pudo actualizar el pronóstico." });
        }

        return Ok(new { message = "Pronóstico actualizado con éxito" });
    }

    // 3. OBTENER LA PORRA DE UN USUARIO PARA UN PARTIDO CONCRETO
    // GET: /api/porras/partido/{partidoId}/usuario/{usuarioId}
    // Útil para que Angular sepa si debe mostrar los botones de "+" y "-" o el resultado que ya apostó
    [HttpGet("partido/{partidoId}/usuario/{usuarioId}")]
    [Authorize]
    public async Task<ActionResult<Porra>> GetPorraUsuarioPartido(int partidoId, string usuarioId)
    {
        // Extraer el UsuarioId del token JWT para validar propiedad
        var usuarioIdToken = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (usuarioIdToken == null)
        {
            return Unauthorized(new { message = "Token inválido" });
        }

        // VALIDACION DE PROPIEDAD: Solo puede ver su propia porra
        if (usuarioIdToken != usuarioId)
        {
            return Forbid("No puedes ver porras de otro usuario");
        }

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

    // 5. OBTENER EL HISTORIAL DE PORRAS DE UN USUARIO (Para su perfil)
    // GET: /api/porras/usuario/{usuarioId}
    [HttpGet("usuario/{usuarioId}")]
    [Authorize]
    public async Task<ActionResult<List<Porra>>> GetPorrasPorUsuario(string usuarioId)
    {
        // Extraer el UsuarioId del token JWT para validar propiedad
        var usuarioIdToken = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (usuarioIdToken == null)
        {
            return Unauthorized(new { message = "Token inválido" });
        }

        // VALIDACION DE PROPIEDAD: Solo puede ver su propio historial
        if (usuarioIdToken != usuarioId)
        {
            return Forbid("No puedes ver el historial de porras de otro usuario");
        }

        // Buscamos las porras y las ordenamos por fecha de apuesta (las más recientes primero)
        var porras = await _porras.Find(p => p.UsuarioId == usuarioId)
            .SortByDescending(p => p.FechaPorra)
            .ToListAsync();

        return Ok(porras);
    }
}

