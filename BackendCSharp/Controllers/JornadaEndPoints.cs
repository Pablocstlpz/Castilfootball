using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;

namespace Backend_CSharp.Controllers
{
    [ApiController]
    [Route("api/jornada")]
    public class JornadaController : ControllerBase
    {
        private readonly HttpClient _http;

        public JornadaController(HttpClient http, IConfiguration config)
        {
            _http = http;
            _http.BaseAddress = new Uri("https://api.football-data.org/v4/");
            _http.DefaultRequestHeaders.Add("X-Auth-Token", config["FootballApi:ApiKey"]);
        }

        // 1. OBTENER DATOS DE LA COMPETICIÓN (Para saber la jornada actual en la vida real)
        // Ruta: GET api/jornada/actual
        [HttpGet("actual")]
        public async Task<IActionResult> GetJornadaActual()
        {
            // 1. Primero averiguamos en qué jornada estamos según la API
            var infoLiga = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>("competitions/PD");
            int jornadaHoy = infoLiga.GetProperty("currentSeason").GetProperty("currentMatchday").GetInt32();

            // 2. Buscamos los datos de esa jornada
            var dataPartidos = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>($"competitions/PD/matches?matchday={jornadaHoy}");

            // 3. Extraemos ÚNICAMENTE el array "matches"
            var soloPartidos = dataPartidos.GetProperty("matches");

            // 4. Verificamos si TODOS los partidos han terminado
            bool todosTerminados = true;
            foreach (var partido in soloPartidos.EnumerateArray())
            {
                var status = partido.GetProperty("status").GetString();
                if (status != "FINISHED")
                {
                    todosTerminados = false;
                    break;
                }
            }

            // 5. Si todos han terminado, obtenemos la siguiente jornada
            if (todosTerminados)
            {
                jornadaHoy++;
                var dataPartidosSiguiente = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>($"competitions/PD/matches?matchday={jornadaHoy}");
                soloPartidos = dataPartidosSiguiente.GetProperty("matches");
            }

            // 6. Devolvemos la lista de partidos de la jornada actual o siguiente
            return Ok(soloPartidos);
        }

        // 2. OBTENER PARTIDOS DE UNA JORNADA ESPECÍFICA
        // Ruta: GET api/jornada/{matchday} (Ejemplo: api/jornada/31)
        [HttpGet("{matchday}")]
        public async Task<IActionResult> GetJornadaEspecifica(int matchday)
        {
            // 1. Buscamos los datos de esa jornada en concreto
            var dataPartidos = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>($"competitions/PD/matches?matchday={matchday}");

            // 2. Extraemos ÚNICAMENTE el array "matches" (¡Esta es la línea que faltaba aquí!)
            var soloPartidos = dataPartidos.GetProperty("matches");

            // 3. Devolvemos solo la lista de partidos
            return Ok(soloPartidos);
        }

        // 3. OBTENER DETALLE DE UN PARTIDO ESPECÍFICO POR ID
        // Ruta: GET api/jornada/partido/{id} (Ejemplo: api/jornada/partido/544505)
        [HttpGet("partido/{id}")]
        public async Task<IActionResult> GetDetallePartido(int id)
        {
            try
            {
                // Llamamos al endpoint específico de la API para un solo partido
                // Ruta externa: https://api.football-data.org/v4/matches/{id}
                var partido = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>($"matches/{id}");

                // Aquí no extraemos .GetProperty("matches") porque la respuesta YA es el partido.
                // Lo devolvemos directamente para que Angular lo reciba tal cual.
                return Ok(partido);
            }
            catch (HttpRequestException ex)
            {
                // Si el ID no existe o la API da error, devolvemos un 404 o el error correspondiente
                return NotFound(new { mensaje = $"No se encontró el partido con ID {id}", error = ex.Message });
            }
        }
    }
}