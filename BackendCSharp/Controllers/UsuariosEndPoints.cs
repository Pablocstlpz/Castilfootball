using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity.Data;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;

namespace Backend_CSharp.Controllers;

[ApiController]
[Route("/api/usuarios")] // La ruta será: /api/usuarios
public class UsuariosController : ControllerBase
{
    private readonly IMongoCollection<Usuario> _usuarios;
    // CORRECCIÓN: Añadimos la colección de porras para poder borrarlas en cascada
    private readonly IMongoCollection<Porra> _porras;

    public UsuariosController(MongoDbService mongo)
    {
        //le pedimos al servicio la tabla "Usuarios" usando el modelo Usuario
        _usuarios = mongo.GetCollection<Usuario>("Usuarios");

        // CORRECCIÓN: Inicializamos la colección de porras
        _porras = mongo.GetCollection<Porra>("porras");
    }

    // 1. LISTAR TODOS
    //la ruta para acceder sera /api/usuarios
    [HttpGet]
    public async Task<ActionResult<List<Usuario>>> Get()
    {
        //recojo todos los usuarios de la tabla Usuarios, el filtro es _ => true para que no 
        // filtre nada y me devuelva todos los usuarios
        var usuarios = await _usuarios.Find(_ => true).ToListAsync();

        //valido que haya usuarios, si no hay devuelvo un mensaje de que no hay usuarios registrados
        if (usuarios.Count == 0) return NotFound("No hay usuarios registrados");

        //si hay usuarios, los devuelvo
        return Ok(usuarios);
    }

    //LISTAR TODOS ORDENADOS POR PUNTOS (RANKING)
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
    //la ruta para acceder sera /api/usuarios/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<Usuario>> Get(string id)
    {
        //busco el usuario por su id, si no lo encuentra guardo null
        var usuario = await _usuarios.Find(u => u.Id == id).FirstOrDefaultAsync();

        //si el usuario es null, devuelvo un mensaje de que no se encontro el usuario
        if (usuario == null) return NotFound("Usuario no encontrado");

        //si lo encuentra, lo devuelvo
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

        // busco al usuario
        var usuario = await _usuarios.Find(
            u => u.Email == request.Email && u.Password == request.Password
        ).FirstOrDefaultAsync();

        // si el usuario es null
        if (usuario == null)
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
            email = usuario.Email, // Añadido para que Angular pueda buscar por email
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
            .Set(u => u.Password, usuarioActualizado.Password);

        var resultado = await _usuarios.UpdateOneAsync(u => u.Id == id, update);

        if (resultado.MatchedCount == 0) return NotFound(new { message = "Usuario no actualizado" });

        return Ok(usuarioActualizado);
    }

    // 5. BORRAR USUARIO
    //la ruta para acceder sera /api/usuarios/{id} con metodo DELETE
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        // 1. Intentamos borrar al usuario
        var resultado = await _usuarios.DeleteOneAsync(u => u.Id == id);

        // 2. Si no se borró nadie, salimos ya. No hace falta buscar porras.
        if (resultado.DeletedCount == 0)
        {
            return NotFound(new { message = "El usuario no existe o ya fue eliminado" });
        }

        // 3. CORRECCIÓN: Ahora usamos _porras (con el nombre correcto de la variable)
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

        // Configuramos Cloudinary
        Account cuenta = new Account(
            "dypzwjovm",
            "942295872741331",
            "mcZPeQD2DVXUejgEzPYg-JUYsUQ"
        );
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
}