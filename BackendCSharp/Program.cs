using Backend_CSharp.Data; // Asegúrate de que este sea el namespace de tu carpeta Data
using Backend_CSharp.Services;
using System.Text.Json;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// --- 1. CONFIGURACIÓN DE SERVICIOS ---

// Activa el soporte para controladores (Busca en la carpeta Controllers)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Esto hace que el JSON sea camelCase (minúsculas) automáticamente
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

// Añade esta línea para que .NET sepa darle el HttpClient a tu controlador
builder.Services.AddHttpClient<Backend_CSharp.Controllers.ClasificacionController>();

// REGISTRO DE MONGODB: 
// Lo registramos como Singleton para que la conexión se abra una sola vez 
// y se comparta en todos los controladores.
builder.Services.AddSingleton<MongoDbService>();
builder.Services.AddScoped<IEmailService, EmailService>();

//cliente de football-data.org compartido por el controlador de porras y el procesador de resultados
builder.Services.AddHttpClient<FootballDataService>(client => client.Timeout = TimeSpan.FromSeconds(15));

//PUNTUACIÓN AUTOMÁTICA
//cada 10 minutos (Puntuacion:IntervaloMinutos) puntúa las porras de los partidos terminados
builder.Services.AddScoped<ProcesadorResultadosService>();
//Puntuacion:Activo permite apagar el trabajo (por ejemplo en las pruebas)
if (builder.Configuration.GetValue("Puntuacion:Activo", true))
{
    builder.Services.AddHostedService<ProcesadorResultadosWorker>();
}

//MODO DEMO
//siembra datos de ejemplo y los reinicia cada hora; las acciones con [BloqueadoEnDemo] responden 403
builder.Services.AddScoped<DemoSemillaService>();
if (builder.Configuration.GetValue("Demo:Activo", false))
{
    builder.Services.AddHostedService<DemoReinicioWorker>();
}

//DETRÁS DE UN PROXY (nginx del frontend en el despliegue con Docker)
//sin esto, el rate limit por IP vería siempre la IP del proxy y todos los visitantes
//compartirían el mismo límite. Solo se activa con Proxy:Activo = true, porque confiar
//en X-Forwarded-For sin un proxy delante permitiría falsear la IP
var detrasDeProxy = builder.Configuration.GetValue("Proxy:Activo", false);
if (detrasDeProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        //la API no publica puertos: solo le llega tráfico del nginx de la red de Docker
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

// Configura CORS con allowlist de orígenes permitidos
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?.Where(origin => !string.IsNullOrWhiteSpace(origin))
    .ToArray() ?? Array.Empty<string>();

if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("Debes configurar al menos un origen en Cors:AllowedOrigins.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendOrigins", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Habilitar la caché en memoria (IMemoryCache)
builder.Services.AddMemoryCache();

//CONFIGURACION DE JWT (MODO SIMPLE)
//solo necesito la clave para firmar y validar token
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException("Falta configurar Jwt:Key en appsettings/user-secrets");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            //valido firma y expiración del token
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,

            //modo simple: no validamos issuer/audience
            ValidateIssuer = false,
            ValidateAudience = false,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

//creo un limitador de peticiones para el login para evitar ataques de fuerza bruta
builder.Services.AddRateLimiter(options =>
{
    //guardo el código de error que quiero devolver cuando se supere el límite (opcional, por defecto es 429 Too Many Requests)
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    //defino una política de limitación de peticiones llamada "LoginRateLimit" que se aplicará al endpoint de login
    options.AddPolicy("LoginRateLimit", httpContext =>
    {
        //defino la clave de partición para el limitador, en este caso usaré la IP del cliente para limitar por IP
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        //defino el limitador de tipo Fixed Window (ventana fija) que permite un número máximo de intentos en un período de tiempo determinado
        return RateLimitPartition.GetFixedWindowLimiter(
            //la clave de partición será la IP del cliente, así cada IP tendrá su propio contador de intentos
            partitionKey: ip,
            //defino la configuracion del limitador
            factory: _ => new FixedWindowRateLimiterOptions
            {
                //limite de intentos permitidos antes de bloquear
                PermitLimit = 5,                     // 5 intentos
                //tiempo que dura la ventana de bloqueo después de superar el límite
                Window = TimeSpan.FromMinutes(1),    // por minuto
                //si se permiten o no las solicitudes en exceso mientras se espera a que termine la ventana (en este caso no se permiten)
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    //POLITICA PARA ENDPOINTS QUE ENVÍAN CORREOS (registro y reenvío de verificación)
    //evita que se usen para mandar correos masivos desde mi servidor SMTP
    options.AddPolicy("EmailRateLimit", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ip,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,                     // 5 correos
                Window = TimeSpan.FromMinutes(15),   // cada 15 minutos
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });

    //POLITICA PARA ENDPOINTS PUBLICOS DE CLASIFICACION
    //evita abuso/spam de consultas en rutas públicas
    options.AddPolicy("ClasificacionRateLimit", httpContext =>
    {
        //limito también por IP para repartir cuota por cliente
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ip,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                //permito más volumen que login porque son consultas de lectura
                PermitLimit = 60,                    // 60 peticiones
                Window = TimeSpan.FromMinutes(1),    // por minuto
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});

var app = builder.Build();

//ÍNDICES ÚNICOS
//el código ya comprueba los duplicados, pero dos peticiones a la vez podrían colarse;
//el índice único es la garantía final (email de usuario y una porra por usuario y partido)
await app.Services.GetRequiredService<MongoDbService>().CrearIndicesAsync(app.Logger);

// --- 2. CONFIGURACIÓN DE REGLAS (MIDDLEWARE) ---

if (detrasDeProxy)
{
    app.UseForwardedHeaders();
}

// Activa la política de CORS que creamos arriba
app.UseCors("FrontendOrigins");

// Activa el limitador de peticiones (rate limiter) para que se aplique a las rutas que lo necesiten
app.UseRateLimiter();

//activo autenticación y autorización para endpoints con [Authorize]
app.UseAuthentication();
app.UseAuthorization();

// Mapea las rutas automáticas de tus controladores
app.MapControllers();

//indicar en localhost:5000/ que se ha accedido al backend
app.MapGet("/", () => "¡Bienvenido al Backend de C#!");

//comprobación de salud para Docker
app.MapGet("/api/salud", () => Results.Ok(new { estado = "ok" }));

// ¡Arranca el servidor!
app.Run();

//necesario para que las pruebas de integración puedan arrancar la API (WebApplicationFactory<Program>)
public partial class Program { }
