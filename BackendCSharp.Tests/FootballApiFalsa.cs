using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;

namespace BackendCSharp.Tests;

// Sustituye a football-data.org: responde a las dos rutas que usa FootballDataService
// con los partidos que cada prueba registra. Cada prueba usa ids de partido propios
// porque el servicio guarda los partidos 2 minutos en caché.
public class FootballApiFalsa : HttpMessageHandler
{
    private readonly ConcurrentDictionary<int, (DateTime Fecha, string Estado, int? Home, int? Away)> _partidos = new();

    public void Partido(int id, DateTime fechaUtc, string estado, int? golesHome = null, int? golesAway = null) =>
        _partidos[id] = (fechaUtc, estado, golesHome, golesAway);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken ct)
    {
        var ruta = peticion.RequestUri!.PathAndQuery;

        if (ruta.Contains("/competitions/PD/matches") && ruta.Contains("status=FINISHED"))
        {
            var terminados = _partidos
                .Where(p => p.Value.Estado == "FINISHED")
                .Select(p => new
                {
                    id = p.Key,
                    utcDate = p.Value.Fecha.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                    homeTeam = new { name = $"Local {p.Key}", crest = "https://crests.example/local.png" },
                    awayTeam = new { name = $"Visitante {p.Key}", crest = "https://crests.example/visitante.png" },
                    score = new { fullTime = new { home = p.Value.Home, away = p.Value.Away } },
                });
            return Task.FromResult(Json(new { matches = terminados }));
        }

        var prefijo = "/v4/matches/";
        if (ruta.StartsWith(prefijo) && int.TryParse(ruta[prefijo.Length..], out var id))
        {
            return Task.FromResult(_partidos.TryGetValue(id, out var p)
                ? Json(new { id, utcDate = p.Fecha.ToString("yyyy-MM-ddTHH:mm:ssZ"), status = p.Estado })
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static HttpResponseMessage Json(object cuerpo) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(cuerpo), System.Text.Encoding.UTF8, "application/json"),
    };
}
