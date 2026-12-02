using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace Backend_CSharp.Services;

//estado de un partido que necesito para validar porras
public record EstadoPartido(int Id, DateTime FechaUtc, string Estado);

//equipo de un partido (nombre y escudo, como los guarda la porra)
public record EquipoPartido(string Nombre, string Escudo);

//resultado final de un partido terminado
public record ResultadoPartido(int Id, int GolesHome, int GolesAway, DateTime FechaUtc, EquipoPartido Home, EquipoPartido Away);

//CLIENTE DE FOOTBALL-DATA.ORG
//lo usan dos sitios (el controlador de porras y el procesador de resultados),
//por eso vive en un servicio y no repetido en cada controlador
public class FootballDataService
{
    //estados en los que el partido todavía no ha empezado
    private static readonly string[] EstadosSinEmpezar = ["SCHEDULED", "TIMED"];

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;

    public FootballDataService(HttpClient http, IConfiguration config, IMemoryCache cache)
    {
        _http = http;
        _cache = cache;

        //leo la configuración una sola vez y fallo con un mensaje claro si falta
        var baseUrl = config["FootballApi:BaseUrl"];
        var apiKey = config["FootballApi:ApiKey"];
        var cabecera = config["FootballApi:TokenHeader"] ?? "X-Auth-Token";

        if (string.IsNullOrWhiteSpace(baseUrl) || !Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException("FootballApi:BaseUrl no está configurada o no es una URL válida.");
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("FootballApi:ApiKey no está configurada en el servidor.");
        }

        _http.BaseAddress = uri;
        _http.DefaultRequestHeaders.Remove(cabecera);
        _http.DefaultRequestHeaders.TryAddWithoutValidation(cabecera, apiKey);
    }

    //indica si un partido admite pronósticos (no ha empezado)
    public static bool AdmitePronosticos(EstadoPartido partido, DateTime ahoraUtc) =>
        EstadosSinEmpezar.Contains(partido.Estado) && partido.FechaUtc > ahoraUtc;

    //OBTENER UN PARTIDO
    //devuelve null si el partido no existe en la API
    //lo guardo 2 minutos en caché: el plan gratuito permite 10 peticiones por minuto
    public async Task<EstadoPartido?> ObtenerPartidoAsync(int id, CancellationToken ct = default)
    {
        return await _cache.GetOrCreateAsync($"partido:{id}", async entrada =>
        {
            entrada.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);

            using var respuesta = await _http.GetAsync($"matches/{id}", ct);
            if (respuesta.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
            respuesta.EnsureSuccessStatusCode();

            var json = await respuesta.Content.ReadFromJsonAsync<JsonElement>(ct);
            return new EstadoPartido(
                json.GetProperty("id").GetInt32(),
                json.GetProperty("utcDate").GetDateTime().ToUniversalTime(),
                json.GetProperty("status").GetString() ?? string.Empty);
        });
    }

    //OBTENER LOS PARTIDOS TERMINADOS DE LALIGA
    //una sola petición para toda la temporada en lugar de una por partido
    public async Task<IReadOnlyList<ResultadoPartido>> ObtenerPartidosTerminadosAsync(CancellationToken ct = default)
    {
        var json = await _http.GetFromJsonAsync<JsonElement>("competitions/PD/matches?status=FINISHED", ct);
        var resultados = new List<ResultadoPartido>();

        foreach (var partido in json.GetProperty("matches").EnumerateArray())
        {
            //marcador al final del tiempo reglamentario (en liga no hay prórroga)
            var marcador = partido.GetProperty("score").GetProperty("fullTime");
            var home = marcador.GetProperty("home");
            var away = marcador.GetProperty("away");

            //si la API aún no tiene el marcador, el partido se procesa en la siguiente pasada
            if (home.ValueKind != JsonValueKind.Number || away.ValueKind != JsonValueKind.Number)
            {
                continue;
            }

            resultados.Add(new ResultadoPartido(
                partido.GetProperty("id").GetInt32(),
                home.GetInt32(),
                away.GetInt32(),
                partido.TryGetProperty("utcDate", out var fecha) ? fecha.GetDateTime().ToUniversalTime() : DateTime.MinValue,
                LeerEquipo(partido, "homeTeam"),
                LeerEquipo(partido, "awayTeam")));
        }

        return resultados;
    }

    //nombre y escudo de un equipo; vacíos si la API no los trae
    private static EquipoPartido LeerEquipo(JsonElement partido, string campo)
    {
        if (!partido.TryGetProperty(campo, out var equipo) || equipo.ValueKind != JsonValueKind.Object)
        {
            return new EquipoPartido(string.Empty, string.Empty);
        }

        static string Texto(JsonElement e, string nombre) =>
            e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : string.Empty;

        return new EquipoPartido(Texto(equipo, "name"), Texto(equipo, "crest"));
    }
}
