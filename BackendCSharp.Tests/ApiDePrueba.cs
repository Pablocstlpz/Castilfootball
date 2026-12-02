using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Nodes;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using Backend_CSharp.Services;
using EphemeralMongo;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;

namespace BackendCSharp.Tests;

// La API real (Program.cs entero) en memoria, contra un MongoDB de usar y tirar
// y con football-data.org sustituida por FootballApiFalsa.
// EphemeralMongo descarga mongod la primera vez; sin internet, MONGO_BIN puede apuntar a uno ya descargado.
public class ApiDePrueba : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string ClaveJwt = "clave-jwt-solo-para-pruebas-con-mas-de-32-caracteres";

    // contraseña de los usuarios que crea CrearUsuarioAsync
    public const string PasswordUsuario = "Clave2026!";

    private IMongoRunner? _mongo;

    public FootballApiFalsa Football { get; } = new();

    public IMongoCollection<Porra> Porras =>
        Services.GetRequiredService<MongoDbService>().GetCollection<Porra>("porras");

    public IMongoCollection<Usuario> Usuarios =>
        Services.GetRequiredService<MongoDbService>().GetCollection<Usuario>("usuarios");

    public async Task InitializeAsync()
    {
        // BinaryDirectory no admite null: solo se asigna si MONGO_BIN existe
        var opciones = new MongoRunnerOptions();
        var binarios = Environment.GetEnvironmentVariable("MONGO_BIN");
        if (!string.IsNullOrEmpty(binarios))
        {
            opciones.BinaryDirectory = binarios;
        }
        _mongo = await MongoRunner.RunAsync(opciones);

        // Program.cs lee la configuración antes de builder.Build(), así que la paso
        // por variables de entorno: es lo primero que lee WebApplication.CreateBuilder
        Environment.SetEnvironmentVariable("ConnectionStrings__MongoDb", _mongo.ConnectionString);
        Environment.SetEnvironmentVariable("MongoDbSettings__DatabaseName", "pruebas");
        Environment.SetEnvironmentVariable("Jwt__Key", ClaveJwt);
        Environment.SetEnvironmentVariable("FootballApi__ApiKey", "clave-falsa");
        // el trabajo en segundo plano se apaga: las pruebas llaman al procesador cuando quieren
        Environment.SetEnvironmentVariable("Puntuacion__Activo", "false");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
            services.AddHttpClient<FootballDataService>()
                .ConfigurePrimaryHttpMessageHandler(() => Football));
    }

    // un usuario nuevo en la BD, con sus estadísticas a cero
    public async Task<Usuario> CrearUsuarioAsync()
    {
        var usuario = new Usuario
        {
            Nombre = "Jugador",
            Email = $"{Guid.NewGuid():N}@prueba.test",
            Password = BCrypt.Net.BCrypt.HashPassword(PasswordUsuario, workFactor: 4),
            EmailVerificado = true,
        };
        await Usuarios.InsertOneAsync(usuario);
        return usuario;
    }

    // token firmado igual que el de UsuariosController (claim NameIdentifier con el id)
    public static string TokenDe(Usuario usuario)
    {
        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ClaveJwt)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            claims: [new Claim(ClaimTypes.NameIdentifier, usuario.Id!)],
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credenciales);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task<(HttpStatusCode Status, JsonNode? Datos)> PeticionAsync(
        HttpMethod metodo, string ruta, Usuario? usuario = null, object? cuerpo = null)
    {
        using var cliente = CreateClient();
        if (usuario is not null)
        {
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenDe(usuario));
        }

        var peticion = new HttpRequestMessage(metodo, ruta)
        {
            Content = cuerpo is null ? null : JsonContent.Create(cuerpo),
        };
        var respuesta = await cliente.SendAsync(peticion);
        var texto = await respuesta.Content.ReadAsStringAsync();
        return (respuesta.StatusCode, texto.Length == 0 ? null : JsonNode.Parse(texto));
    }

    // el cuerpo que manda el frontend al crear o editar una porra
    public static object CuerpoPorra(int partidoId, int golesHome, int golesAway) => new
    {
        partidoId,
        homeTeam = "Local",
        awayTeam = "Visitante",
        imagenHomeTeam = "https://crests.example/local.png",
        imagenAwayTeam = "https://crests.example/visitante.png",
        golesHome,
        golesAway,
    };

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        _mongo?.Dispose();
    }
}

// todas las clases de pruebas comparten la misma API: la configuración va por variables
// de entorno, que son de todo el proceso, y dos APIs a la vez se pisarían
[CollectionDefinition("api")]
public class ColeccionApi : ICollectionFixture<ApiDePrueba>;
