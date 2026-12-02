using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using Backend_CSharp.Services;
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
using Backend_CSharp.Middlewares;

namespace Backend_CSharp.Controllers;

[ApiController]
//ruta base común para todos los endpoints de este controlador
[Route("/api/usuarios")]
public class UsuariosController : ControllerBase
{
    //mínimo 8 caracteres, al menos 1 mayúscula y 1 carácter especial
    private static readonly Regex PasswordPolicyRegex = new(@"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{8,}$", RegexOptions.Compiled);

    //colección de usuarios en MongoDB
    private readonly IMongoCollection<Usuario> _usuarios;

    //colección de porras para hacer borrado en cascada al eliminar usuario
    private readonly IMongoCollection<Porra> _porras;

    //colección de registros pendientes de verificación de email
    private readonly IMongoCollection<RegistroPendiente> _registrosPendientes;

    //configuración (appsettings + user-secrets)
    private readonly IConfiguration _config;

    //servicio de email para enviar bienvenida al registrarse
    private readonly IEmailService _emailService;

    //logger para registrar errores no críticos (e.g. fallo de email)
    private readonly ILogger<UsuariosController> _logger;

    //clave JWT ya transformada a formato criptográfico para firmar tokens
    private readonly SymmetricSecurityKey _jwtSecurityKey;

    //minutos de duración del token JWT
    private readonly int _jwtMinutes;

    //constructor del controlador
    public UsuariosController(MongoDbService mongo, IConfiguration config, IEmailService emailService, ILogger<UsuariosController> logger)
    {
        //me conecto a la colección Usuarios
        _usuarios = mongo.GetCollection<Usuario>("usuarios");

        //me conecto a la colección porras
        _porras = mongo.GetCollection<Porra>("porras");

        //me conecto a la colección de registros pendientes de verificación
        _registrosPendientes = mongo.GetCollection<RegistroPendiente>("registros_pendientes");

        //guardo acceso a configuración
        _config = config;

        //guardo servicio de email
        _emailService = emailService;

        //guardo logger
        _logger = logger;

      //CONFIGURACIÓN JWT (SIMPLE)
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

    //VALIDACIÓN DE PROPIEDAD DEL USUARIO (JWT)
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

        //CREACIÓN DEL JWT
        //monto token con claims + expiración + firma
        var token = new JwtSecurityToken(
            claims: claims,
            expires: expira,
            signingCredentials: creds
        );

        //SERIALIZACIÓN A STRING
        //paso token a string para devolverlo al frontend
        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        //DEVUELVO token y fecha de expiración
        return (tokenString, expira);
    }

    //LISTAR RANKING
    //método GET - /api/usuarios/ranking
    [HttpGet("ranking")]
    public async Task<ActionResult> GetRanking()
    {
        //busco todos los usuarios sin filtro
        var top100 = await _usuarios.Find(_ => true)
            //ordeno primero por puntos descendente
            .SortByDescending(u => u.Puntos)
            //si hay empate a puntos, ordeno por acertadas descendente
            .ThenByDescending(u => u.Acertadas)
            //limito a 100 usuarios para no devolver una lista enorme
            .Limit(100)
            //proyecto solo los campos necesarios para el ranking
            .Project(u => new
            {
                Id = u.Id,
                Nombre = u.Nombre,
                Puntos = u.Puntos,
                Acertadas = u.Acertadas,
                Porras = u.Porras,
                ImagenPerfil = u.ImagenPerfil,
            })
            //convierto el resultado a lista
            .ToListAsync();

        //devuelvo el ranking
        return Ok(top100);
    }

    //OBTENER PERFIL PROPIO
    //método GET - /api/usuarios/{id}
    [Authorize]
    [HttpGet("{id}")]
    public async Task<ActionResult> Get(string id)
    {
        //si intenta acceder a un id distinto al del token, bloqueo acceso
        if (!EsMismoUsuarioToken(id))
        {
            return Forbid();
        }

        //busco el usuario por id
        var usuario = await _usuarios.Find(u => u.Id == id).FirstOrDefaultAsync();

        //si no existe, devuelvo 404
        if (usuario == null) return NotFound("Usuario no encontrado");

        //calculo posición general real para devolverla actualizada
        int posicionCalculada = await CalcularPosicionGeneralAsync(usuario);

        //devuelvo perfil sin contraseña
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

    //LOGIN
    //método POST - /api/usuarios/login
    [EnableRateLimiting("LoginRateLimit")]
    [HttpPost("login")]
    public async Task<ActionResult<Usuario>> Login([FromBody] LoginRequest request)
    {
        //valido que email y contraseña no vengan vacíos
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { error = "Email y contraseña son obligatorios." });
        }

        //normalizo el email igual que en registro para evitar errores por mayúsculas/minúsculas
        var emailLogin = request.Email.Trim().ToLowerInvariant();

        //busco usuario por email
        var usuario = await _usuarios.Find(u => u.Email == emailLogin).FirstOrDefaultAsync();

        //si no existe usuario o contraseña incorrecta, devuelvo unauthorized
        if (usuario == null || !BCrypt.Net.BCrypt.Verify(request.Password, usuario.Password))
        {
            return Unauthorized(new { error = "Email o contraseña incorrectas." });
        }

        //genero token JWT para sesión autenticada
        var jwt = GenerarTokenJwtSimple(usuario);

        //calculo posición general para devolverla actualizada
        int posicionCalculada = await CalcularPosicionGeneralAsync(usuario);

        //devuelvo token y datos de sesión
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
        //verificación email
        [Required(ErrorMessage = "El email es obligatorio")]
        //valida formato correcto de email
        [EmailAddress(ErrorMessage = "Email no válido")]
        //campo donde se guarda el email
        public string Email { get; set; } = null!;

        //propiedad Password que llega desde frontend
        //verificación password
        [Required(ErrorMessage = "Debes introducir una contraseña")]
        //valida longitud mínima de contraseña
        [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
        [RegularExpression(@"^(?=.*[A-Z])(?=.*[^a-zA-Z0-9]).{8,}$", ErrorMessage = "La contraseña debe tener al menos 8 caracteres, una mayúscula y un carácter especial")]
        //campo donde se guarda la contraseña en claro (antes de hashear)
        public string Password { get; set; } = null!;

        //propiedad Name que llega desde frontend
        //verificación nombre
        [Required(ErrorMessage = "El nombre es obligatorio")]
        //campo donde se guarda el nombre
        public string Name { get; set; } = null!;
    }

    //método POST
    //limitado por IP: cada registro envía un correo y no quiero que se use para mandar spam
    [EnableRateLimiting("EmailRateLimit")]
    [BloqueadoEnDemo]
    [HttpPost]
    public async Task<IActionResult> Post([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var email = request.Email.Trim().ToLowerInvariant();
        var nombre = request.Name.Trim();
        var password = request.Password;

        if (string.IsNullOrWhiteSpace(nombre))
            return BadRequest(new { error = "El nombre es obligatorio." });

        if (!CumplePoliticaPassword(password))
            return BadRequest(new { error = "La contraseña debe tener al menos 8 caracteres, una mayúscula y un carácter especial." });

        //compruebo que no exista ya un usuario verificado con ese email
        var existe = await _usuarios.Find(u => u.Email == email).AnyAsync();
        if (existe)
            return BadRequest(new { error = "El correo electrónico ya está registrado." });

        //borro cualquier registro pendiente anterior con ese email
        await _registrosPendientes.DeleteManyAsync(r => r.Email == email);

        var token = Guid.NewGuid().ToString("N");
        var expira = DateTime.UtcNow.AddMinutes(15);

        var registroPendiente = new RegistroPendiente
        {
            Nombre = nombre,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Token = token,
            Expira = expira
        };

        await _registrosPendientes.InsertOneAsync(registroPendiente);

        try
        {
            await _emailService.SendVerificationEmailAsync(email, nombre, token, HttpContext.RequestAborted);
        }
        catch (Exception exEmail)
        {
            _logger.LogError(exEmail, "No se pudo enviar el email de verificación a {Email}", email);
        }

        return Ok(new { message = "Revisa tu correo para completar el registro." });
    }

    //ACTUALIZAR NOMBRE DE USUARIO
    //DTO para recibir el nuevo nombre desde el body
    public class UpdateNameRequest
    {
        //el nuevo nombre es obligatorio
        [Required(ErrorMessage = "El nombre de usuario no puede estar vacío.")]
        public string NombreNuevo { get; set; } = null!;
    }

    [Authorize]
    [BloqueadoEnDemo]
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
    [BloqueadoEnDemo]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        //solo el propietario del token puede borrarse
        if (!EsMismoUsuarioToken(id))
        {
            return Forbid();
        }

        //elimino el documento de usuario
        var resultado = await _usuarios.DeleteOneAsync(u => u.Id == id);

        //si no se eliminó ninguno, no existía
        if (resultado.DeletedCount == 0)
        {
            return NotFound(new { message = "El usuario no existe o ya fue eliminado" });
        }

        //elimino también sus porras para mantener consistencia de datos
        await _porras.DeleteManyAsync(p => p.UsuarioId == id);

        return Ok(new { message = "Usuario y sus pronósticos eliminados correctamente" });
    }

    // 6. SUBIR AVATAR
    // POST: /api/usuarios/{id}/avatar
    [Authorize]
    [BloqueadoEnDemo]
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

      //VERIFICACIÓN DE USUARIO
        var existeUsuario = await _usuarios.Find(u => u.Id == id).AnyAsync();
        if (!existeUsuario)
        {
            return NotFound(new { error = "Usuario no encontrado." });
        }

      //VERIFICACIÓN DE TAMAÑO
        const long maxTamanoBytes = 2 * 1024 * 1024;
        if (archivo.Length > maxTamanoBytes)
        {
            return BadRequest(new { error = "La imagen supera el tamaño máximo permitido (2MB)." });
        }

      //VERIFICACIÓN DE TIPO MIME Y EXTENSIÓN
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

      //VERIFICACIÓN DE CONFIGURACIÓN CLOUDINARY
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
    [BloqueadoEnDemo]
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

    //REENVIAR CORREO DE VERIFICACIÓN
    //método POST - /api/usuarios/reenviar-verificacion
    public class ReenviarVerificacionRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;
    }

    //limitado por IP por el mismo motivo que el registro: envía un correo
    [EnableRateLimiting("EmailRateLimit")]
    [BloqueadoEnDemo]
    [HttpPost("reenviar-verificacion")]
    public async Task<IActionResult> ReenviarVerificacion([FromBody] ReenviarVerificacionRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { error = "El email es obligatorio." });

        var email = request.Email.Trim().ToLowerInvariant();

        var registro = await _registrosPendientes.Find(r => r.Email == email).FirstOrDefaultAsync();

        if (registro == null)
            return BadRequest(new { error = "No hay ningún registro pendiente con ese email." });

        var nuevoToken = Guid.NewGuid().ToString("N");
        var nuevaExpiracion = DateTime.UtcNow.AddMinutes(15);

        var updateToken = Builders<RegistroPendiente>.Update
            .Set(r => r.Token, nuevoToken)
            .Set(r => r.Expira, nuevaExpiracion);

        await _registrosPendientes.UpdateOneAsync(r => r.Id == registro.Id, updateToken);

        try
        {
            await _emailService.SendVerificationEmailAsync(email, registro.Nombre, nuevoToken, HttpContext.RequestAborted);
        }
        catch (Exception exEmail)
        {
            _logger.LogError(exEmail, "No se pudo reenviar el email de verificación a {Email}", email);
        }

        return Ok(new { message = "Correo reenviado correctamente." });
    }

    //VERIFICAR EMAIL
    //método GET - /api/usuarios/verificar?token=XXXX
    [HttpGet("verificar")]
    public async Task<IActionResult> VerificarEmail([FromQuery] string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return Redirect(UrlResultadoVerificacion("invalido"));

        var registro = await _registrosPendientes.Find(r => r.Token == token).FirstOrDefaultAsync();

        if (registro == null)
            return Redirect(UrlResultadoVerificacion("invalido"));

        if (registro.Expira < DateTime.UtcNow)
        {
            await _registrosPendientes.DeleteOneAsync(r => r.Id == registro.Id);
            return Redirect(UrlResultadoVerificacion("expirado"));
        }

        var nuevoUsuario = new Usuario
        {
            Nombre = registro.Nombre,
            Email = registro.Email,
            Password = registro.PasswordHash,
            ImagenPerfil = null,
            Puntos = 0,
            Porras = 0,
            Acertadas = 0,
            Falladas = 0,
            Nulas = 0,
            PosicionGeneral = 0,
            EmailVerificado = true
        };

        try
        {
            await _usuarios.InsertOneAsync(nuevoUsuario);
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            await _registrosPendientes.DeleteOneAsync(r => r.Id == registro.Id);
            return Redirect(UrlResultadoVerificacion("invalido"));
        }

        await _registrosPendientes.DeleteOneAsync(r => r.Id == registro.Id);

        return Redirect(UrlResultadoVerificacion("ok"));
    }

    //URL DEL FRONTEND PARA EL RESULTADO DE LA VERIFICACIÓN
    //sale de AppSettings:FrontendUrl para que funcione igual en local y desplegado
    private string UrlResultadoVerificacion(string estado)
    {
        var frontend = _config["AppSettings:FrontendUrl"];
        if (string.IsNullOrWhiteSpace(frontend))
        {
            frontend = "http://localhost:4200";
        }

        return $"{frontend.TrimEnd('/')}/verificar-email?status={estado}";
    }

    //CALCULAR POSICIÓN GENERAL DEL USUARIO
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