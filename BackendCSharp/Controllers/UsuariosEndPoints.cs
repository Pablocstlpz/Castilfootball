using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;

namespace Backend_CSharp.Controllers;

[ApiController]
[Route("api/[controller]")] // La ruta será: /api/usuarios
public class UsuariosController : ControllerBase
{
    private readonly IMongoCollection<Usuario> _usuarios;

    public UsuariosController(MongoDbService mongo)
    {
        // Le pedimos al servicio la tabla "Usuarios" usando tu modelo Usuario
        _usuarios = mongo.GetCollection<Usuario>("Usuarios");
    }

    // 1. LISTAR TODOS
    [HttpGet]
    public async Task<ActionResult<List<Usuario>>> Get()
    {
        var usuarios = await _usuarios.Find(_ => true).ToListAsync();            
        
        return Ok(usuarios);

    }

    // 2. OBTENER UNO POR ID
    [HttpGet("{id}")]
    public async Task<ActionResult<Usuario>> Get(string id)
    {
        var usuario = await _usuarios.Find(u => u.Id == id).FirstOrDefaultAsync();
        if (usuario == null) return NotFound("Usuario no encontrado");
        return Ok(usuario);
    }

    // 3. CREAR USUARIO (Registro)
    [HttpPost]
    public async Task<IActionResult> Post(Usuario nuevoUsuario)
    {
        // Aquí podrías añadir lógica de: "¿Ya existe este Email?" antes de insertar
        await _usuarios.InsertOneAsync(nuevoUsuario);
        return CreatedAtAction(nameof(Get), new { id = nuevoUsuario.Id }, nuevoUsuario);
    }

    // 4. ACTUALIZAR USUARIO
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(string id, Usuario usuarioActualizado)
    {
        var resultado = await _usuarios.ReplaceOneAsync(u => u.Id == id, usuarioActualizado);

        if (resultado.MatchedCount == 0) return NotFound();

        return NoContent();
    }

    // 5. BORRAR USUARIO
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var resultado = await _usuarios.DeleteOneAsync(u => u.Id == id);

        if (resultado.DeletedCount == 0) return NotFound();

        return NoContent();
    }
}