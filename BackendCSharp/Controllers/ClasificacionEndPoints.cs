using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;

namespace Backend_CSharp.Controllers
{
    [ApiController]
    [Route("api/clasificacion")]
    public class ClasificacionController : ControllerBase
    {
        private readonly HttpClient _http;

        public ClasificacionController(HttpClient http, IConfiguration config)
        {
            _http = http;
            _http.BaseAddress = new Uri("https://api.football-data.org/v4/");
            _http.DefaultRequestHeaders.Add("X-Auth-Token", config["FootballApi:ApiKey"]);
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            // 1. Pedimos todo el JSON como un objeto dinámico
            var data = await _http.GetFromJsonAsync<dynamic>("competitions/PD/standings");

            //1.5 Paso los datos a un objeto de C# para poder acceder a sus propiedades
            var tablaClasificacion = data.GetProperty("standings")[0].GetProperty("table");

            // 2. Devolvemos TODO el JSON para comprobar que funciona
            return Ok(tablaClasificacion);
        }
    }
}