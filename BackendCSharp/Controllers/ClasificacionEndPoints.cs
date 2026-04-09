using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net.Http.Json;

namespace Backend_CSharp.Controllers
{
    [ApiController]
    [Route("api/clasificacion")]
    [EnableRateLimiting("ClasificacionRateLimit")]
    public class ClasificacionController : ControllerBase
    {
        private readonly HttpClient _http;

        //RESPUESTA DEL HELPER API
        //uso esta clase simple para devolver datos o error sin tuplas
        private class RespuestaApi
        {
            //guardo datos como dynamic para acceder de forma más directa
            public dynamic? Datos { get; set; }
            public IActionResult? Error { get; set; }
        }

        public ClasificacionController(HttpClient http, IConfiguration config)
        {
            _http = http;

            //VERIFICACION DE BASE URL FOOTBALL
            //leo la url base desde configuración para no dejarla fija en código
            var urlApi = config["FootballApi:BaseUrl"];

            //si falta o viene vacía, lanzo error controlado al arrancar
            if (string.IsNullOrWhiteSpace(urlApi))
            {
                throw new InvalidOperationException("FootballApi:BaseUrl no está configurada en el servidor.");
            }

            //si la url no es válida, lanzo error claro
            if (!Uri.TryCreate(urlApi, UriKind.Absolute, out var uriApi))
            {
                throw new InvalidOperationException("FootballApi:BaseUrl no tiene un formato de URL válido.");
            }

            //si todo está bien, guardo la base address en el cliente HTTP
            _http.BaseAddress = uriApi;

            //VERIFICACION DE API KEY FOOTBALL
            //leo la api key desde configuración
            var tokenApi = config["FootballApi:ApiKey"];

            //si no existe o viene vacía, lanzo error controlado al arrancar
            //así evitamos peticiones rotas en runtime difíciles de diagnosticar
            if (string.IsNullOrWhiteSpace(tokenApi))
            {
                throw new InvalidOperationException("FootballApi:ApiKey no está configurada en el servidor.");
            }

            //CONTROL DE CABECERA TOKEN
            //si por cualquier motivo ya existe la cabecera, la elimino primero
            //para evitar duplicados o errores al volver a configurar este cliente
            if (_http.DefaultRequestHeaders.Contains("X-Auth-Token"))
            {
                _http.DefaultRequestHeaders.Remove("X-Auth-Token");
            }

            //añado la cabecera de token de forma segura
            //TryAddWithoutValidation devuelve false si no se pudo añadir
            if (!_http.DefaultRequestHeaders.TryAddWithoutValidation("X-Auth-Token", tokenApi))
            {
                throw new InvalidOperationException("No se pudo configurar la cabecera X-Auth-Token.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            //llamo al helper común para pedir JSON de forma segura
            var res = await PedirDatosApi("competitions/PD/standings", "clasificación");
            if (res.Error != null) return res.Error;

            try
            {
                //con dynamic accedo directo a standings -> table
                var tabla = res.Datos.GetProperty("standings")[0].GetProperty("table");

                // 2. Devolvemos tabla de clasificación
                return Ok(tabla);
            }
            catch (Exception)
            {
                //si la estructura no viene como esperamos, devolvemos error controlado
                return StatusCode(502, new { error = "La respuesta de clasificación no trae la estructura esperada (standings/table)." });
            }
        }

        //OBTENER DATOS EQUIPO
        [HttpGet("{id}")]
        public async Task<IActionResult> GetEquipo(int id)
        {
            //VERIFICACION DE ID
            //si el id es menor o igual que 0, corto la ejecución porque no es válido
            if (id <= 0)
            {
                return BadRequest(new { error = "El id del equipo debe ser mayor que 0." });
            }

            //llamo al helper común para pedir JSON de forma segura
            var res = await PedirDatosApi($"teams/{id}", "equipos");
            if (res.Error != null) return res.Error;

            // 2. Devolvemos TODO el JSON
            return Ok(res.Datos);
        }

        //HELPER COMUN PARA LLAMADAS HTTP EXTERNAS
        //centralizo el try/catch para no repetirlo en todos los endpoints
        private async Task<RespuestaApi> PedirDatosApi(string ruta, string contexto)
        {
            try
            {
                //hago la petición HTTP al proveedor externo y la deserializo como dynamic
                var datos = await _http.GetFromJsonAsync<dynamic>(ruta);

                //si todo va bien, devuelvo datos
                return new RespuestaApi { Datos = datos };
            }
            catch (HttpRequestException)
            {
                //este error suele ser por conexión caída, DNS, SSL o respuesta HTTP problemática
                //devuelvo 503 porque el problema está en el servicio externo o conectividad
                return new RespuestaApi
                {
                    Error = StatusCode(503, new { error = $"No se pudo conectar con el proveedor de {contexto}." })
                };
            }
            catch (TaskCanceledException)
            {
                //este error suele indicar timeout (la API tardó demasiado)
                //devuelvo 504 para indicar tiempo de espera agotado
                return new RespuestaApi
                {
                    Error = StatusCode(504, new { error = $"La petición de {contexto} tardó demasiado." })
                };
            }
            catch (Exception)
            {
                //cualquier otro error no previsto lo controlo aquí para no romper el endpoint
                //devuelvo 500 porque es un error interno no clasificado
                return new RespuestaApi
                {
                    Error = StatusCode(500, new { error = $"Error interno al obtener datos de {contexto}." })
                };
            }
        }
    }
}