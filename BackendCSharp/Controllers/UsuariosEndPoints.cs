using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;

namespace Backend_CSharp.Controllers;

[ApiController]
[Route("/api/usuarios")] // La ruta será: /api/usuarios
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

    // 2.5 OBTENER UNO POR EMAIL (Login)
    [HttpGet("email/{email}")]
    public async Task<ActionResult<Usuario>> GetByEmail(string email)
    {
        var usuario = await _usuarios.Find(u => u.Email == email).FirstOrDefaultAsync();
        if (usuario == null) return NotFound("Usuario no encontrado");
        return Ok(usuario);
    }

    // 3. CREAR USUARIO (Registro)
    [HttpPost]
    public async Task<IActionResult> Post(Usuario nuevoUsuario)
    {
        // 1. CAPA DE VALIDACIÓN DEL MODELO (Anotaciones)
        //Compreuba las validaciones del modelo Usuario, si no se cumplen devuelve los errores
        if (!ModelState.IsValid)
        {
            // Devuelve automáticamente los errores que definiste en el modelo
            return BadRequest(ModelState);
        }

        //Validacion de email repetido
        //si existe un usuario con el mismo email no se guardara el usuario
        var existe = await _usuarios.Find(u => u.Email == nuevoUsuario.Email).AnyAsync();
        if (existe)
        {
            //retorno error
            return BadRequest(new { error = "El correo electrónico ya está registrado." });
        }

        //validacion Contraseña
        if (nuevoUsuario.Password.Length < 8)
        {
            return BadRequest(new { error = "La contraseña debe tener al menos 8 caracteres." });
        }

        await _usuarios.InsertOneAsync(nuevoUsuario);
        return CreatedAtAction(nameof(Get), new { id = nuevoUsuario.Id }, nuevoUsuario);
    }

    // 4. ACTUALIZAR USUARIO
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(string id, Usuario usuarioActualizado)
    {
        // Validación del modelo
        if (!ModelState.IsValid) {
            return BadRequest(ModelState);
        }

        //validar si existe el usuario con el id proporcionado, si no existe devuelve error
        var existe = await _usuarios.Find(u => u.Id == id).AnyAsync();
        if (!existe) {
            return NotFound("Usuario no encontrado");
        }

        //asegurar el id al usuario actualizado
        usuarioActualizado.Id = id;

        //actualizar el usuario en la base de datos usando UpdateDefinitionBuilder
        //evita alterar el campo _id que es inmutable en MongoDB
        var update = Builders<Usuario>.Update
            .Set(u => u.Nombre, usuarioActualizado.Nombre)
            .Set(u => u.Email, usuarioActualizado.Email)
            .Set(u => u.Password, usuarioActualizado.Password);

        var resultado = await _usuarios.UpdateOneAsync(u => u.Id == id, update);

        //si no se actualizo ningun documento, devuelve error
        if (resultado.MatchedCount == 0) return NotFound();

        return Ok(usuarioActualizado);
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