using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity.Data;

namespace Backend_CSharp.Controllers;

[ApiController]
[Route("/api/noticias")] // La ruta será: /api/noticias
public class NoticiasController : ControllerBase
{
    private readonly IMongoCollection<Noticia> _noticias;

    public NoticiasController(MongoDbService mongo)
    {
        //le pedimos al servicio la tabla "noticias" usando el modelo Noticias
        _noticias = mongo.GetCollection<Noticia>("noticias");
    }

    // 1. LISTAR TODOS
    //la ruta para acceder sera /api/noticias
    [HttpGet]
    public async Task<ActionResult<List<Noticia>>> Get()
    {
        //recojo todas las noticias de la tabla Noticias, el filtro es _ => true para que no 
        //filtre nada y me devuelva todas las noticias
        var noticias = await _noticias.Find(_ => true).ToListAsync();

        //valido que haya noticias, si no hay devuelvo un mensaje de que no hay noticias registradas
        if (noticias.Count == 0) return NotFound("No hay noticias registradas");

        //si hay usuarios, los devuelvo
        return Ok(noticias);

    }

    // 2. OBTENER UNO POR ID
    //la ruta para acceder sera /api/usuarios/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<Noticia>> Get(string id)
    {
        //busco la noticia por su id, si no lo encuentra guardo null
        var noticia = await _noticias.Find(u => u.Id == id).FirstOrDefaultAsync();

        //si la noticia es null, devuelvo un mensaje de que no se encontro la noticia
        if (noticia == null) return NotFound("Noticia no encontrado");

        //si lo encuentra, lo devuelvo
        return Ok(noticia);
    }

    //// 2.5 LOGIN (Email + Password desde formulario)
    ////la ruta para acceder sera /api/usuarios/login
    //[HttpPost("login")]
    //public async Task<ActionResult<Usuario>> Login([FromBody] LoginRequest request)
    //{
    //    //valido que email y password no vengan vacios
    //    if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
    //    {
    //        //si estan vacios devuelven error
    //        return BadRequest(new { error = "Email y contraseña son obligatorios." });
    //    }

    //    //busco al usuario
    //    var usuario = await _usuarios.Find(
    //        //si tiene el mismo email y password que el formulario, lo guardo, sino guardo null
    //        u => u.Email == request.Email && u.Password == request.Password
    //        //especifico que es el primero que se encuentre, solamente hay uno
    //        //ya que el email es unico, pero es para que no siga buscando
    //    ).FirstOrDefaultAsync();

    //    //si el usuario es null
    //    if (usuario == null)
    //    {
    //        //devuelvo que es incorrecto el login
    //        return Unauthorized(new { error = "Email o contraseña incorrectas." });
    //    }

    //    //si existe, devuelvo el nombre del usuario
    //    return Ok(new
    //    {
    //        id = usuario.Id,
    //        nombre = usuario.Nombre,
    //        puntos = usuario.Puntos,
    //        porras = usuario.Porras,
    //        acertadas = usuario.Acertadas,
    //        falladas = usuario.Falladas,
    //        nulas = usuario.Nulas,
    //        posicionSemanal = usuario.PosicionSemanal,
    //        posicionGeneral = usuario.PosicionGeneral
    //    });
    //}

    //// 3. CREAR USUARIO (Registro)
    ////la ruta para acceder sera /api/usuarios con metodo POST y se envia por body
    //[HttpPost]
    //public async Task<IActionResult> Post(Usuario nuevoUsuario)
    //{
    //    //valido que cumpla las validaciones del modelo Usuario
    //    if (!ModelState.IsValid)
    //    {
    //        //si no las cumple, devuelvo un error con el detalle 
    //        //de las validaciones que no se cumplen
    //        return BadRequest(ModelState);
    //    }

    //    //SI SE PASA LA VALIDACION DE MODELO VALIDO MAS A FONDO

    //    //VALIDACION EMAIL UNICO
    //    //si ya existe un usuario con el mismo email, devuelvo un error
    //    //busco usuario con ese email, si lo encuentro lo guardo, si no lo encuentro guardo null
    //    var existe = await _usuarios.Find(u => u.Email == nuevoUsuario.Email).AnyAsync();

    //    //si existe un usuario con ese email
    //    if (existe)
    //    {
    //        //retorno error
    //        return BadRequest(new { error = "El correo electrónico ya está registrado." });
    //    }

    //    //VALIDACION CONTRASEÑA MINIMA 8 CARACTERES
    //    //compruebo si la contraseña tiene al menos 8 caracteres
    //    if (nuevoUsuario.Password.Length < 8)
    //    {
    //        //si no lo tiene devuelvo un error
    //        return BadRequest(new { error = "La contraseña debe tener al menos 8 caracteres." });
    //    }

    //    //si se pasan las validaciones, inserto el nuevo usuario en la base de datos
    //    await _usuarios.InsertOneAsync(nuevoUsuario);
    //    //devuelvo un mensaje de que ha sido creado el usuario
    //    return Ok(new { message = "Usuario creado correctamente" });
    //}

    //// 4. ACTUALIZAR USUARIO
    ////la ruta para acceder sera /api/usuarios/{id} con metodo PUT y se envia por body
    //[HttpPut("{id}")]
    //public async Task<IActionResult> Put(string id, Usuario usuarioActualizado)
    //{
    //    //valido que cumpla las validaciones del modelo Usuario
    //    if (!ModelState.IsValid)
    //    {
    //        //si no las cumple, devuelvo un error con el detalle 
    //        //de las validaciones que no se cumplen
    //        return BadRequest(ModelState);
    //    }

    //    //SI SE PASA LA VALIDACION DE MODELO VALIDO MAS A FONDO


    //    //VALIDAR EXISTE USUARIO
    //    //busco el usuario por su id, si lo encuentro lo guardo, si no lo encuentro guardo null
    //    var existe = await _usuarios.Find(u => u.Id == id).AnyAsync();
    //    //si es null
    //    if (!existe)
    //    {
    //        //devuelvo un mensaje de que no se encontro el usuario
    //        return NotFound(new { message = "Usuario no encontrado" });
    //    }

    //    //ACTUALIZACION
    //    //actualizo con update y .set cada campo que quiero actualizar, en este caso el nombre, email y password
    //    var update = Builders<Usuario>.Update
    //        .Set(u => u.Nombre, usuarioActualizado.Nombre)
    //        .Set(u => u.Email, usuarioActualizado.Email)
    //        .Set(u => u.Password, usuarioActualizado.Password);

    //    //gvuardo el resultado de la actualizacion
    //    var resultado = await _usuarios.UpdateOneAsync(u => u.Id == id, update);

    //    //si no se actualizo ningun documento, devuelvo un mensaje de que no se actualizo el usuario
    //    if (resultado.MatchedCount == 0) return NotFound(new { message = "Usuario no actualizado" });

    //    return Ok(usuarioActualizado);
    //}

    //// 5. BORRAR USUARIO
    ////la ruta para acceder sera /api/usuarios/{id} con metodo DELETE
    //[HttpDelete("{id}")]
    //public async Task<IActionResult> Delete(string id)
    //{
    //    //busco el usuario por su id, si lo encuentro lo borro y guardo el resultado, si no lo encuentro guardo null
    //    var resultado = await _usuarios.DeleteOneAsync(u => u.Id == id);

    //    //si no se borro ningun documento, devuelvo un mensaje de que no se elimino
    //    if (resultado.DeletedCount == 0) return NotFound(new { message = "Usuario no eliminado" });

    //    //si se borro, devuelvo un mensaje de que se elimino correctamente
    //    return Ok(new { message = "Usuario eliminado correctamente" });
    //}
}