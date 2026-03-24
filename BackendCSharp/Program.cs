using Backend_CSharp.Data; // Asegúrate de que este sea el namespace de tu carpeta Data
using System.Text.Json;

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

// Configura CORS: Abre las puertas para que Angular pueda entrar
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirTodo", policy =>
    {
        policy.AllowAnyOrigin()   // Permite que Angular conecte desde cualquier puerto
              .AllowAnyHeader()   // Permite enviar datos en el cuerpo (JSON)
              .AllowAnyMethod();  // Permite GET, POST, PUT, DELETE
    });
});

// Habilitar la caché en memoria (IMemoryCache)
builder.Services.AddMemoryCache();

var app = builder.Build();

// --- 2. CONFIGURACIÓN DE REGLAS (MIDDLEWARE) ---

// Activa la política de CORS que creamos arriba
app.UseCors("PermitirTodo");

// Mapea las rutas automáticas de tus controladores
app.MapControllers();

//indicar en localhost:5000/ que se ha accedido al backend
app.MapGet("/", () => "¡Bienvenido al Backend de C#!");

// ¡Arranca el servidor!
app.Run();

