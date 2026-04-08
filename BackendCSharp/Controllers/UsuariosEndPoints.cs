using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity.Data;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Configuration; // IMPORTANTE: Para poder leer los secretos

namespace Backend_CSharp.Controllers;

[ApiController]
[Route("/api/usuarios")] // La ruta será: /api/usuarios
public class UsuariosController : ControllerBase
{
    private readonly IMongoCollection<Usuario> _usuarios;
    private readonly IMongoCollection<Porra> _porras;
    private readonly IConfiguration _config; // Variable para los secretos

    public UsuariosController(MongoDbService mongo, IConfiguration config)
    {
        // le pedimos al servicio la tabla "Usuarios" usando el modelo Usuario
        _usuarios = mongo.GetCollection<Usuario>("Usuarios");

        // inicializamos la colección de porras para el borrado en cascada
        _porras = mongo.GetCollection<Porra>("porras");

        // guardamos la configuración
        _config = config;
    }

    // 1. LISTAR TODOS
    // la ruta para acceder sera /api/usuarios
    [HttpGet]
    public async Task<ActionResult<List<Usuario>>> Get()
    {
        // recojo todos los usuarios de la tabla Usuarios
        var usuarios = await _usuarios.Find(_ => true).ToListAsync();

        // valido que haya usuarios
        if (usuarios.Count == 0) return NotFound("No hay usuarios registrados");

        return Ok(usuarios);
    }

    // LISTAR TODOS ORDENADOS POR PUNTOS (RANKING)
    // GET: /api/usuarios/ranking
    [HttpGet("ranking")]
    public async Task<ActionResult> GetRanking()
    {
        // Buscamos, ordenamos, limitamos a 100 y PROYECTAMOS solo lo que nos interesa
        var top100 = await _usuarios.Find(_ => true)
            .SortByDescending(u => u.Puntos)
            .ThenByDescending(u => u.Acertadas)
            .Limit(100)
            .Project(u => new
            {
                Id = u.Id,
                Nombre = u.Nombre,
                Puntos = u.Puntos,
                Acertadas = u.Acertadas,
                Porras = u.Porras,
                ImagenPerfil = u.ImagenPerfil,
            })
            .ToListAsync();

        return Ok(top100);
    }

    // 2. OBTENER UNO POR ID
    // la ruta para acceder sera /api/usuarios/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<Usuario>> Get(string id)
    {
        // busco el usuario por su id
        var usuario = await _usuarios.Find(u => u.Id == id).FirstOrDefaultAsync();

        if (usuario == null) return NotFound("Usuario no encontrado");

        return Ok(usuario);
    }

    // 2.5 LOGIN (Email + Password desde formulario)
    [HttpPost("login")]
    public async Task<ActionResult<Usuario>> Login([FromBody] LoginRequest request)
    {
        // valido que email y password no vengan vacios
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { error = "Email y contraseña son obligatorios." });
        }

        // busco al usuario por email
        var usuario = await _usuarios.Find(u => u.Email == request.Email).FirstOrDefaultAsync();

        // si el usuario es null o la contraseña NO coincide con la encriptada
        if (usuario == null || !BCrypt.Net.BCrypt.Verify(request.Password, usuario.Password))
        {
            return Unauthorized(new { error = "Email o contraseña incorrectas." });
        }

        // --- MAGIA DEL RANKING: CALCULAMOS SU POSICIÓN EN TIEMPO REAL ---
        long usuariosPorEncima = await _usuarios.CountDocumentsAsync(u =>
            u.Puntos > usuario.Puntos ||
            (u.Puntos == usuario.Puntos && u.Acertadas > usuario.Acertadas)
        );

        int posicionCalculada = (int)usuariosPorEncima + 1;

        return Ok(new
        {
            id = usuario.Id,
            nombre = usuario.Nombre,
            email = usuario.Email,
            puntos = usuario.Puntos,
            porras = usuario.Porras,
            acertadas = usuario.Acertadas,
            falladas = usuario.Falladas,
            nulas = usuario.Nulas,
            imagenPerfil = usuario.ImagenPerfil,
            posicionGeneral = posicionCalculada
        });
    }

    // 3. CREAR USUARIO (Registro)
    [HttpPost]
    public async Task<IActionResult> Post(Usuario nuevoUsuario)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        // VALIDACION EMAIL UNICO
        var existe = await _usuarios.Find(u => u.Email == nuevoUsuario.Email).AnyAsync();

        if (existe)
        {
            return BadRequest(new { error = "El correo electrónico ya está registrado." });
        }

        // VALIDACION CONTRASEÑA MINIMA 8 CARACTERES
        if (nuevoUsuario.Password.Length < 8)
        {
            return BadRequest(new { error = "La contraseña debe tener al menos 8 caracteres." });
        }

        // ENCRIPTAR CONTRASEÑA ANTES DE GUARDAR
        nuevoUsuario.Password = BCrypt.Net.BCrypt.HashPassword(nuevoUsuario.Password);

        await _usuarios.InsertOneAsync(nuevoUsuario);
        return Ok(new { message = "Usuario creado correctamente" });
    }

    // 4. ACTUALIZAR USUARIO
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(string id, Usuario usuarioActualizado)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var existe = await _usuarios.Find(u => u.Id == id).AnyAsync();
        if (!existe)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        var update = Builders<Usuario>.Update
            .Set(u => u.Nombre, usuarioActualizado.Nombre)
            .Set(u => u.Email, usuarioActualizado.Email)
            .Set(u => u.Password, BCrypt.Net.BCrypt.HashPassword(usuarioActualizado.Password)); // Encriptamos si la cambia

        var resultado = await _usuarios.UpdateOneAsync(u => u.Id == id, update);

        if (resultado.MatchedCount == 0) return NotFound(new { message = "Usuario no actualizado" });

        return Ok(usuarioActualizado);
    }

    // 5. BORRAR USUARIO
    // la ruta para acceder sera /api/usuarios/{id} con metodo DELETE
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        // 1. Intentamos borrar al usuario
        var resultado = await _usuarios.DeleteOneAsync(u => u.Id == id);

        // 2. Si no se borró nadie, salimos
        if (resultado.DeletedCount == 0)
        {
            return NotFound(new { message = "El usuario no existe o ya fue eliminado" });
        }

        // 3. Borrado en cascada: eliminamos sus porras
        await _porras.DeleteManyAsync(p => p.UsuarioId == id);

        return Ok(new { message = "Usuario y sus pronósticos eliminados correctamente" });
    }

    // 6. Subir imagen de perfil
    [HttpPost("{id}/avatar")]
    public async Task<IActionResult> SubirAvatar(string id, IFormFile archivo)
    {
        if (archivo == null || archivo.Length == 0)
        {
            return BadRequest(new { error = "No se ha enviado ninguna imagen." });
        }

        // Leemos las claves directamente desde los User Secrets
        string cloudName = _config["Cloudinary:CloudName"];
        string apiKey = _config["Cloudinary:ApiKey"];
        string apiSecret = _config["Cloudinary:ApiSecret"];

        // Configuramos Cloudinary
        Account cuenta = new Account(cloudName, apiKey, apiSecret);
        Cloudinary cloudinary = new Cloudinary(cuenta);

        var uploadParams = new ImageUploadParams()
        {
            File = new FileDescription(archivo.FileName, archivo.OpenReadStream()),
            Transformation = new Transformation().Width(500).Height(500).Crop("fill").Gravity("face")
        };

        var uploadResult = await cloudinary.UploadAsync(uploadParams);

        if (uploadResult.Error != null)
        {
            return BadRequest(new { error = uploadResult.Error.Message });
        }

        string urlImagen = uploadResult.SecureUrl.ToString();

        var updateDefinition = Builders<Usuario>.Update.Set(u => u.ImagenPerfil, urlImagen);
        await _usuarios.UpdateOneAsync(u => u.Id == id, updateDefinition);

        return Ok(new { url = urlImagen });
    }

    // 7. Actualizar contraseña de un usuario
    [HttpPut("password/{id}")]
    public async Task<IActionResult> ActualizarPassword(string id, [FromBody] PasswordUpdateRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            return BadRequest(new { error = "Debes indicar tu contraseña actual." });
        }

        // verifico que la nueva contraseña no esté vacía y tenga al menos 8 caracteres
        if (string.IsNullOrWhiteSpace(request.NuevaPassword) || request.NuevaPassword.Length < 8)
        {
            return BadRequest(new { error = "La nueva contraseña debe tener al menos 8 caracteres." });
        }

        var usuario = await _usuarios.Find(u => u.Id == id).FirstOrDefaultAsync();

        if (usuario == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        // valido la contraseña actual antes de permitir el cambio
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, usuario.Password))
        {
            return Unauthorized(new { error = "La contraseña actual no es correcta." });
        }

        // Encripto la nueva contraseña
        string hashPassword = BCrypt.Net.BCrypt.HashPassword(request.NuevaPassword);

        var updateDefinition = Builders<Usuario>.Update.Set(u => u.Password, hashPassword);

        // intento actualizar la contraseña del usuario con el id proporcionado
        var resultado = await _usuarios.UpdateOneAsync(u => u.Id == id, updateDefinition);

        // si no se encontró el usuario o no se actualizó
        if (resultado.MatchedCount == 0)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        return Ok(new { message = "Contraseña actualizada correctamente" });
    }
}