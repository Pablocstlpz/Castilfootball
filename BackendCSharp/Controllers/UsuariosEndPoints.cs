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

    public UsuariosController(MongoDbService mongo)
    {
        //le pedimos al servicio la tabla "Usuarios" usando el modelo Usuario
        _usuarios = mongo.GetCollection<Usuario>("Usuarios");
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
        // Buscamos, ordenamos, limitamos a 50 y PROYECTAMOS solo lo que nos interesa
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
    //la ruta para acceder sera /api/usuarios/login
    [HttpPost("login")]
    public async Task<ActionResult<Usuario>> Login([FromBody] LoginRequest request)
    {
        // valido que email y password no vengan vacios
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            // si estan vacios devuelven error
            return BadRequest(new { error = "Email y contraseña son obligatorios." });
        }

        // busco al usuario
        var usuario = await _usuarios.Find(
            // si tiene el mismo email y password que el formulario, lo guardo, sino guardo null
            u => u.Email == request.Email && u.Password == request.Password
        // especifico que es el primero que se encuentre, solamente hay uno
        // ya que el email es unico, pero es para que no siga buscando
        ).FirstOrDefaultAsync();

        // si el usuario es null
        if (usuario == null)
        {
            // devuelvo que es incorrecto el login
            return Unauthorized(new { error = "Email o contraseña incorrectas." });
        }

        // --- MAGIA DEL RANKING: CALCULAMOS SU POSICIÓN EN TIEMPO REAL ---
        // Contamos cuánta gente está estrictamente por encima de él en la tabla.
        // Condición 1: Que tengan más puntos.
        // Condición 2: Que tengan los mismos puntos, pero MÁS porras acertadas (desempate).
        long usuariosPorEncima = await _usuarios.CountDocumentsAsync(u =>
            u.Puntos > usuario.Puntos ||
            (u.Puntos == usuario.Puntos && u.Acertadas > usuario.Acertadas)
        );

        // Si hay 15 personas mejores que él, él es el número 16.
        int posicionCalculada = (int)usuariosPorEncima + 1;


        // si existe, devuelvo los datos del usuario
        return Ok(new
        {
            id = usuario.Id,
            nombre = usuario.Nombre,
            puntos = usuario.Puntos,
            porras = usuario.Porras,
            acertadas = usuario.Acertadas,
            falladas = usuario.Falladas,
            nulas = usuario.Nulas,
            imagenPerfil = usuario.ImagenPerfil,
            posicionGeneral = posicionCalculada // <-- ¡Aquí inyectamos la posición calculada!
        });
    }
    
        // 3. CREAR USUARIO (Registro)
        //la ruta para acceder sera /api/usuarios con metodo POST y se envia por body
        [HttpPost]
    public async Task<IActionResult> Post(Usuario nuevoUsuario)
    {
        //valido que cumpla las validaciones del modelo Usuario
        if (!ModelState.IsValid)
        {
            //si no las cumple, devuelvo un error con el detalle 
            //de las validaciones que no se cumplen
            return BadRequest(ModelState);
        }

        //SI SE PASA LA VALIDACION DE MODELO VALIDO MAS A FONDO

        //VALIDACION EMAIL UNICO
        //si ya existe un usuario con el mismo email, devuelvo un error
        //busco usuario con ese email, si lo encuentro lo guardo, si no lo encuentro guardo null
        var existe = await _usuarios.Find(u => u.Email == nuevoUsuario.Email).AnyAsync();

        //si existe un usuario con ese email
        if (existe){
            //retorno error
            return BadRequest(new { error = "El correo electrónico ya está registrado." });
        }

        //VALIDACION CONTRASEÑA MINIMA 8 CARACTERES
        //compruebo si la contraseña tiene al menos 8 caracteres
        if (nuevoUsuario.Password.Length < 8)
        {
            //si no lo tiene devuelvo un error
            return BadRequest(new { error = "La contraseña debe tener al menos 8 caracteres." });
        }

        //si se pasan las validaciones, inserto el nuevo usuario en la base de datos
        await _usuarios.InsertOneAsync(nuevoUsuario);
        //devuelvo un mensaje de que ha sido creado el usuario
        return Ok(new { message = "Usuario creado correctamente" });
    }

    // 4. ACTUALIZAR USUARIO
    //la ruta para acceder sera /api/usuarios/{id} con metodo PUT y se envia por body
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(string id, Usuario usuarioActualizado)
    {
        //valido que cumpla las validaciones del modelo Usuario
        if (!ModelState.IsValid) {
            //si no las cumple, devuelvo un error con el detalle 
            //de las validaciones que no se cumplen
            return BadRequest(ModelState);
        }

        //SI SE PASA LA VALIDACION DE MODELO VALIDO MAS A FONDO


        //VALIDAR EXISTE USUARIO
        //busco el usuario por su id, si lo encuentro lo guardo, si no lo encuentro guardo null
        var existe = await _usuarios.Find(u => u.Id == id).AnyAsync();
        //si es null
        if (!existe) {
            //devuelvo un mensaje de que no se encontro el usuario
            return NotFound(new { message = "Usuario no encontrado" });
        }

        //ACTUALIZACION
        //actualizo con update y .set cada campo que quiero actualizar, en este caso el nombre, email y password
        var update = Builders<Usuario>.Update
            .Set(u => u.Nombre, usuarioActualizado.Nombre)
            .Set(u => u.Email, usuarioActualizado.Email)
            .Set(u => u.Password, usuarioActualizado.Password);

        //gvuardo el resultado de la actualizacion
        var resultado = await _usuarios.UpdateOneAsync(u => u.Id == id, update);

        //si no se actualizo ningun documento, devuelvo un mensaje de que no se actualizo el usuario
        if (resultado.MatchedCount == 0) return NotFound(new { message = "Usuario no actualizado" });

        return Ok(usuarioActualizado);
    }

    // 5. BORRAR USUARIO
    //la ruta para acceder sera /api/usuarios/{id} con metodo DELETE
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        //busco el usuario por su id, si lo encuentro lo borro y guardo el resultado, si no lo encuentro guardo null
        var resultado = await _usuarios.DeleteOneAsync(u => u.Id == id);

        //si no se borro ningun documento, devuelvo un mensaje de que no se elimino
        if (resultado.DeletedCount == 0) return NotFound(new { message = "Usuario no eliminado" });

        //si se borro, devuelvo un mensaje de que se elimino correctamente
        return Ok(new { message = "Usuario eliminado correctamente" });
    }

    //6. Subir imagen de perfil (Endpoint adicional)
    [HttpPost("{id}/avatar")]
    public async Task<IActionResult> SubirAvatar(string id, IFormFile archivo)
    {
        // 1. Verificamos que venga un archivo
        if (archivo == null || archivo.Length == 0)
        {
            return BadRequest(new { error = "No se ha enviado ninguna imagen." });
        }

        // 2. Configuramos Cloudinary con tus claves (¡Sustituye por las tuyas!)
        // Nota: En un entorno profesional, esto se lee del appsettings.json
        Account cuenta = new Account(
            "dypzwjovm",
            "942295872741331",
            "mcZPeQD2DVXUejgEzPYg-JUYsUQ"
        );
        Cloudinary cloudinary = new Cloudinary(cuenta);

        // 3. Preparamos el archivo para subirlo
        var uploadParams = new ImageUploadParams()
        {
            File = new FileDescription(archivo.FileName, archivo.OpenReadStream()),
            // Opcional: Le decimos a Cloudinary que recorte la foto en un cuadrado perfecto centrado en la cara
            Transformation = new Transformation().Width(500).Height(500).Crop("fill").Gravity("face")
        };

        // 4. Subimos la foto a Cloudinary
        var uploadResult = await cloudinary.UploadAsync(uploadParams);

        // 5. Verificamos si hubo error al subir
        if (uploadResult.Error != null)
        {
            return BadRequest(new { error = uploadResult.Error.Message });
        }

        // 6. Guardamos la URL segura que nos devuelve Cloudinary en nuestro MongoDB
        string urlImagen = uploadResult.SecureUrl.ToString();

        var updateDefinition = Builders<Usuario>.Update.Set(u => u.ImagenPerfil, urlImagen);
        await _usuarios.UpdateOneAsync(u => u.Id == id, updateDefinition);

        // 7. Devolvemos la URL al frontend
        return Ok(new { url = urlImagen });
    }
}