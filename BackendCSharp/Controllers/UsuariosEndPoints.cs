using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using System.ComponentModel.DataAnnotations;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Configuration; // IMPORTANTE: Para poder leer los secretos
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.RegularExpressions;

namespace Backend_CSharp.Controllers;

[ApiController]
[Route("/api/usuarios")] // La ruta base será: /api/usuarios
public class UsuariosController : ControllerBase
{
    //mínimo 8 caracteres, al menos 1 mayúscula y 1 carácter especial
    private static readonly Regex PasswordPolicyRegex = new(@"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{8,}$", RegexOptions.Compiled);

    //colección de usuarios en MongoDB
    private readonly IMongoCollection<Usuario> _usuarios;

    //colección de porras para hacer borrado en cascada al eliminar usuario
    private readonly IMongoCollection<Porra> _porras;

    //configuración (appsettings + user-secrets)
    private readonly IConfiguration _config;

    //clave JWT ya transformada a formato criptográfico para firmar tokens
    private readonly SymmetricSecurityKey _jwtSecurityKey;

    //minutos de duración del token JWT
    private readonly int _jwtMinutes;

    //constructor del controlador
    public UsuariosController(MongoDbService mongo, IConfiguration config)
    {
        //me conecto a la colección Usuarios
        _usuarios = mongo.GetCollection<Usuario>("Usuarios");

        //me conecto a la colección porras
        _porras = mongo.GetCollection<Porra>("porras");

        //guardo acceso a configuración
        _config = config;

      //CONFIGURACION JWT (SIMPLE)
        //leo la clave y minutos de expiración desde configuración
        var jwtKey = _config["Jwt:Key"];
        var jwtMinutesRaw = _config["Jwt:ExpiresMinutes"];

        //si falta algo o está mal, lanzo excepción porque sin JWT no puede arrancar bien
        if (string.IsNullOrWhiteSpace(jwtKey) ||
            string.IsNullOrWhiteSpace(jwtMinutesRaw) ||
            !int.TryParse(jwtMinutesRaw, out _jwtMinutes))
        {
            throw new InvalidOperationException("JWT no está configurado correctamente en el servidor.");
        }

        //transformo la clave de texto a clave de firma
        _jwtSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    }

    //VALIDACION DE PROPIEDAD DEL USUARIO (JWT)
    //compruebo que el id del token sea igual al id de la ruta
    private bool EsMismoUsuarioToken(string id)
    {
        //saco el id del usuario desde el claim NameIdentifier
        var userIdToken = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        //si coincide, el usuario puede operar sobre ese recurso
        return !string.IsNullOrWhiteSpace(userIdToken) && userIdToken == id;
    }

    //valido regla de contraseña fuerte en un único punto
    private static bool CumplePoliticaPassword(string password)
    {
        return !string.IsNullOrWhiteSpace(password) && PasswordPolicyRegex.IsMatch(password);
    }

    //GENERAR TOKEN JWT (MODO SIMPLE)
    //centralizo aquí la creación del token para no repetir código en login
    private (string token, DateTime expira) GenerarTokenJwtSimple(Usuario usuario)
    {
        //CLAIMS DEL TOKEN
        //meto id, nombre y email para identificar al usuario autenticado
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id ?? string.Empty),
            new Claim(ClaimTypes.Name, usuario.Nombre),
            new Claim(ClaimTypes.Email, usuario.Email)
        };

        //FIRMA DEL TOKEN
        //firma HMAC SHA256 con clave secreta del servidor
        var creds = new SigningCredentials(_jwtSecurityKey, SecurityAlgorithms.HmacSha256);

        //CADUCIDAD DEL TOKEN
        //el token dura los minutos configurados en Jwt:ExpiresMinutes
        var expira = DateTime.UtcNow.AddMinutes(_jwtMinutes);

        //CREACION DEL JWT
        //monto token con claims + expiración + firma
        var token = new JwtSecurityToken(
            claims: claims,
            expires: expira,
            signingCredentials: creds
        );

        //SERIALIZACION A STRING
        //paso token a string para devolverlo al frontend
        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        //DEVUELVO token y fecha de expiración
        return (tokenString, expira);
    }

    // 1. LISTAR RANKING
    // GET: /api/usuarios/ranking
    [HttpGet("ranking")]
    public async Task<ActionResult> GetRanking()
    {
        //busco todos los usuarios, los ordeno por puntos y acertadas, y limito a 100
        //además proyecto solo campos útiles para el ranking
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

        //devuelvo ranking
        return Ok(top100);
    }

    // 2. OBTENER PERFIL PROPIO POR ID
    // GET: /api/usuarios/{id}
    [Authorize]
    [HttpGet("{id}")]
    public async Task<ActionResult> Get(string id)
    {
        //si intenta acceder a un id que no es el suyo, bloqueo
        if (!EsMismoUsuarioToken(id))
        {
            return Forbid();
        }

        //busco el usuario por id
        var usuario = await _usuarios.Find(u => u.Id == id).FirstOrDefaultAsync();

        //si no existe, devuelvo 404
        if (usuario == null) return NotFound("Usuario no encontrado");

        //calculo posición general real en el ranking
        int posicionCalculada = await CalcularPosicionGeneralAsync(usuario);

        //devuelvo datos seguros del perfil (sin password)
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
            posicionGeneral = posicionCalculada
        });
    }

    // 2.5 LOGIN
    // POST: /api/usuarios/login
    [EnableRateLimiting("LoginRateLimit")]
    [HttpPost("login")]
    public async Task<ActionResult<Usuario>> Login([FromBody] LoginRequest request)
    {
        //valido que email y password no vengan vacíos
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { error = "Email y contraseña son obligatorios." });
        }

        // Normaliza el email de entrada igual que en el Registro
        var emailLogin = request.Email.Trim().ToLowerInvariant();

        //busco usuario por email
        var usuario = await _usuarios.Find(u => u.Email == emailLogin).FirstOrDefaultAsync();

        //si no existe o password incorrecta, devuelvo unauthorized
        if (usuario == null || !BCrypt.Net.BCrypt.Verify(request.Password, usuario.Password))
        {
            return Unauthorized(new { error = "Email o contraseña incorrectas." });
        }

        //genero token JWT para este usuario
        var jwt = GenerarTokenJwtSimple(usuario);

        //calculo posición general actual
        int posicionCalculada = await CalcularPosicionGeneralAsync(usuario);

        //devuelvo token + datos de sesión del usuario
        return Ok(new
        {
            token = jwt.token,
            expira = jwt.expira,
            id = usuario.Id,
            nombre = usuario.Nombre,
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
    //DTO para recibir datos desde frontend en JSON
    public class RegisterRequest
    {
        //propiedad Email que llega desde frontend
        //verificacion email
        [Required(ErrorMessage = "El email es obligatorio")]
        //valida formato correcto de email
        [EmailAddress(ErrorMessage = "Email no válido")]
        //campo donde se guarda el email
        public string Email { get; set; } = null!;

        //propiedad Password que llega desde frontend
        //verificacion password
        [Required(ErrorMessage = "Debes introducir una contraseña")]
        //valida longitud mínima de contraseña
        [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
        [RegularExpression(@"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{8,}$", ErrorMessage = "La contraseña debe tener al menos 8 caracteres, una mayúscula y un carácter especial")]
        //campo donde se guarda la contraseña en claro (antes de hashear)
        public string Password { get; set; } = null!;

        //propiedad Name que llega desde frontend
        //verificacion nombre
        [Required(ErrorMessage = "El nombre es obligatorio")]
        //campo donde se guarda el nombre
        public string Name { get; set; } = null!;
    }

    //metodo POST
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] RegisterRequest request)
    {
        //VERIFICACIONES
        //valido modelo
        if (!ModelState.IsValid)
        {
            //si no es válido, devuelvo errores de validación
            return BadRequest(ModelState);
        }

        //normalizo email para evitar mayúsculas/minúsculas distintas
        var email = request.Email.Trim().ToLowerInvariant();
        //limpio espacios del nombre
        var nombre = request.Name.Trim();
        //guardo password en variable temporal
        var password = request.Password;

        //si nombre vacío
        if (string.IsNullOrWhiteSpace(nombre))
        {
            //devuelvo error si el nombre viene vacío
            return BadRequest(new { error = "El nombre es obligatorio." });
        }

        //si password no cumple la política de seguridad
        if (!CumplePoliticaPassword(password))
        {
            //devuelvo error si no cumple mínimos de seguridad
            return BadRequest(new { error = "La contraseña debe tener al menos 8 caracteres, una mayúscula y un carácter especial." });
        }

        //busco si ya hay usuario con este email
        var existe = await _usuarios.Find(u => u.Email == email).AnyAsync();
        //si existe, bloqueo registro duplicado
        if (existe)
        {
            //devuelvo error de email repetido
            return BadRequest(new { error = "El correo electrónico ya está registrado." });
        }

      //CREACION USUARIO
        //creo usuario nuevo solo con campos permitidos
        var nuevoUsuario = new Usuario
        {
            //asigno nombre limpio
            Nombre = nombre,
            //asigno email normalizado
            Email = email,
            //hasheo la contraseña antes de guardar
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            //imagen de perfil por defecto vacía
            ImagenPerfil = null,
            //estadísticas iniciales en 0
            Puntos = 0,
            //contador de porras inicial en 0
            Porras = 0,
            //acertadas inicial en 0
            Acertadas = 0,
            //falladas inicial en 0
            Falladas = 0,
            //nulas inicial en 0
            Nulas = 0,
            //posición inicial en 0
            PosicionGeneral = 0
        };

      //INSERCION
        //intento insertar el usuario en Mongo
        try
        {
            //inserto documento en la colección Usuarios
            await _usuarios.InsertOneAsync(nuevoUsuario);
        }
        //capturo caso de carrera cuando ya existe email por índice único
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            //devuelvo error controlado en vez de 500
            return BadRequest(new { error = "El correo electrónico ya está registrado." });
        }

      //CONFIRMACION
        //si todo sale bien, confirmo creación
        return Ok(new { message = "Usuario creado correctamente" });
    }

    // 4. ACTUALIZAR NOMBRE USUARIO (PERFIL)
    //DTO para cambio de nombre
    public class UpdateNameRequest
    {
        [Required(ErrorMessage = "El nombre de usuario no puede estar vacío.")]
        public string NombreNuevo { get; set; } = null!;
    }

    [Authorize]
    [HttpPut("{id}")]
    public async Task<IActionResult> Put(string id, [FromBody] UpdateNameRequest request)
    {
        //solo el dueño puede cambiar su nombre
        if (!EsMismoUsuarioToken(id))
        {
            return Forbid();
        }

        //limpio y valido nombre nuevo
        var nombreNuevo = request.NombreNuevo?.Trim();
        if (string.IsNullOrWhiteSpace(nombreNuevo))
        {
            return BadRequest(new { error = "El nombre de usuario no puede estar vacío." });
        }

        //compruebo existencia de usuario
        var existe = await _usuarios.Find(u => u.Id == id).AnyAsync();
        if (!existe)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        //actualizo solo el nombre
        var update = Builders<Usuario>.Update
            .Set(u => u.Nombre, nombreNuevo);

        var resultado = await _usuarios.UpdateOneAsync(u => u.Id == id, update);

        if (resultado.MatchedCount == 0) return NotFound(new { message = "Usuario no actualizado" });

        return Ok(new { message = "Usuario actualizado correctamente" });
    }

    // 5. BORRAR USUARIO (PERFIL)
    // DELETE: /api/usuarios/{id}
    [Authorize]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        //solo el dueño puede borrarse
        if (!EsMismoUsuarioToken(id))
        {
            return Forbid();
        }

        //borro usuario
        var resultado = await _usuarios.DeleteOneAsync(u => u.Id == id);

        //si no existe
        if (resultado.DeletedCount == 0)
        {
            return NotFound(new { message = "El usuario no existe o ya fue eliminado" });
        }

        //borro sus porras (cascada)
        await _porras.DeleteManyAsync(p => p.UsuarioId == id);

        return Ok(new { message = "Usuario y sus pronósticos eliminados correctamente" });
    }

    // 6. SUBIR AVATAR
    // POST: /api/usuarios/{id}/avatar
    [Authorize]
    [HttpPost("{id}/avatar")]
    public async Task<IActionResult> SubirAvatar(string id, IFormFile archivo)
    {
        //solo el dueño puede subir su avatar
        if (!EsMismoUsuarioToken(id))
        {
            return Forbid();
        }

        //valido que venga archivo
        if (archivo == null || archivo.Length == 0)
        {
            return BadRequest(new { error = "No se ha enviado ninguna imagen." });
        }

      //VERIFICACION DE USUARIO
        var existeUsuario = await _usuarios.Find(u => u.Id == id).AnyAsync();
        if (!existeUsuario)
        {
            return NotFound(new { error = "Usuario no encontrado." });
        }

      //VERIFICACION DE TAMAÑO
        const long maxTamanoBytes = 2 * 1024 * 1024;
        if (archivo.Length > maxTamanoBytes)
        {
            return BadRequest(new { error = "La imagen supera el tamaño máximo permitido (2MB)." });
        }

      //VERIFICACION DE TIPO MIME Y EXTENSION
        var tiposPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg",
            "image/png",
            "image/webp"
        };

        var extensionesPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp"
        };

        var tipoArchivo = archivo.ContentType ?? string.Empty;
        var extension = Path.GetExtension(archivo.FileName ?? string.Empty);

        if (!tiposPermitidos.Contains(tipoArchivo) || !extensionesPermitidas.Contains(extension))
        {
            return BadRequest(new { error = "Formato de imagen no permitido. Usa JPG, PNG o WEBP." });
        }

        //leo configuración cloudinary
        string cloudName = _config["Cloudinary:CloudName"];
        string apiKey = _config["Cloudinary:ApiKey"];
        string apiSecret = _config["Cloudinary:ApiSecret"];

      //VERIFICACION DE CONFIGURACION CLOUDINARY
        if (string.IsNullOrWhiteSpace(cloudName) ||
            string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(apiSecret))
        {
            return StatusCode(500, new { error = "Cloudinary no está configurado correctamente en el servidor." });
        }

        //configuro cliente cloudinary
        Account cuenta = new Account(cloudName, apiKey, apiSecret);
        Cloudinary cloudinary = new Cloudinary(cuenta);

        var uploadParams = new ImageUploadParams()
        {
            File = new FileDescription(archivo.FileName, archivo.OpenReadStream()),
            Transformation = new Transformation().Width(500).Height(500).Crop("fill").Gravity("face")
        };

        //MANEJO DE EXCEPCIONES CLOUDINARY
        ImageUploadResult uploadResult;
        try
        {
            uploadResult = await cloudinary.UploadAsync(uploadParams);
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { error = "No se pudo conectar con el servicio de imágenes. Inténtalo de nuevo." });
        }
        catch (Exception)
        {
            return StatusCode(500, new { error = "Error interno al subir la imagen de perfil." });
        }

        //si cloudinary responde con error funcional
        if (uploadResult.Error != null)
        {
            return BadRequest(new { error = uploadResult.Error.Message });
        }

        //guardo url en usuario
        string urlImagen = uploadResult.SecureUrl.ToString();

        var updateDefinition = Builders<Usuario>.Update.Set(u => u.ImagenPerfil, urlImagen);
        await _usuarios.UpdateOneAsync(u => u.Id == id, updateDefinition);

        return Ok(new { url = urlImagen });
    }

    // 7. ACTUALIZAR CONTRASEÑA (PERFIL)
    // PUT: /api/usuarios/password/{id}
    [Authorize]
    [HttpPut("password/{id}")]
    public async Task<IActionResult> ActualizarPassword(string id, [FromBody] PasswordUpdateRequest request)
    {
        //solo el dueño puede cambiar su password
        if (!EsMismoUsuarioToken(id))
        {
            return Forbid();
        }

        //valido que venga password actual
        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            return BadRequest(new { error = "Debes indicar tu contraseña actual." });
        }

        //valido política de nueva contraseña
        if (!CumplePoliticaPassword(request.NuevaPassword))
        {
            return BadRequest(new { error = "La nueva contraseña debe tener al menos 8 caracteres, una mayúscula y un carácter especial." });
        }

        //busco usuario
        var usuario = await _usuarios.Find(u => u.Id == id).FirstOrDefaultAsync();

        if (usuario == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        //valido password actual
        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, usuario.Password))
        {
            return Unauthorized(new { error = "La contraseña actual no es correcta." });
        }

        //evito que ponga la misma password otra vez
        if (BCrypt.Net.BCrypt.Verify(request.NuevaPassword, usuario.Password))
        {
            return BadRequest(new { error = "La nueva contraseña debe ser diferente a la actual." });
        }

        //hasheo nueva contraseña
        string hashPassword = BCrypt.Net.BCrypt.HashPassword(request.NuevaPassword);

        var updateDefinition = Builders<Usuario>.Update.Set(u => u.Password, hashPassword);

        //actualizo en base de datos
        var resultado = await _usuarios.UpdateOneAsync(u => u.Id == id, updateDefinition);

        if (resultado.MatchedCount == 0)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        return Ok(new { message = "Contraseña actualizada correctamente" });
    }

    //CALCULAR POSICION GENERAL DEL USUARIO
    //centralizo este cálculo para no repetir la misma consulta en varios endpoints
    private async Task<int> CalcularPosicionGeneralAsync(Usuario usuario)
    {
        //cuento cuántos usuarios están por encima en ranking
        long usuariosPorEncima = await _usuarios.CountDocumentsAsync(u =>
            u.Puntos > usuario.Puntos ||
            (u.Puntos == usuario.Puntos && u.Acertadas > usuario.Acertadas)
        );

        //la posición real es los de arriba + 1
        return (int)usuariosPorEncima + 1;
    }
}