using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Net.Http.Json;

namespace Backend_CSharp.Controllers
{
    [ApiController]
    //ruta base común para todos los endpoints de este controlador
    [Route("api/clasificacion")]
    //activo limitador de peticiones para este controlador
    [EnableRateLimiting("ClasificacionRateLimit")]
    public class ClasificacionController : ControllerBase
    {
        //variable para guardar el cliente HTTP que usamos para llamar a football-data
        private readonly HttpClient _http;

        //RESPUESTA DEL HELPER API
        //esta clase sirve para devolver datos o error de forma uniforme
        private class RespuestaApi
        {
            //si la llamada va bien, aquí guardo el JSON recibido
            public dynamic? Datos { get; set; }

            //si la llamada falla, aquí guardo el IActionResult de error preparado
            public IActionResult? Error { get; set; }
        }

        //constructor del controlador
        //inyecto HttpClient para llamadas externas e IConfiguration para leer appsettings/secrets
        public ClasificacionController(HttpClient http, IConfiguration config)
        {
            //guardo en la variable de clase el cliente HTTP inyectado
            _http = http;

            //VERIFICACIÓN BASE URL FOOTBALL API
            //leo la url base desde configuración
            var urlApi = config["FootballApi:BaseUrl"];

            //si no existe o viene vacía, detengo arranque con error claro
            if (string.IsNullOrWhiteSpace(urlApi))
            {
                throw new InvalidOperationException("FootballApi:BaseUrl no está configurada en el servidor.");
            }

            //valido que la url tenga formato absoluto correcto
            if (!Uri.TryCreate(urlApi, UriKind.Absolute, out var uriApi))
            {
                throw new InvalidOperationException("FootballApi:BaseUrl no tiene un formato de URL válido.");
            }

            //asigno la base address al cliente HTTP
            _http.BaseAddress = uriApi;

            //VERIFICACIÓN API KEY FOOTBALL API
            //leo la api key desde configuración
            var tokenApi = config["FootballApi:ApiKey"];

            //si no existe o está vacía, lanzo error para evitar peticiones inválidas
            if (string.IsNullOrWhiteSpace(tokenApi))
            {
                throw new InvalidOperationException("FootballApi:ApiKey no está configurada en el servidor.");
            }

            //si ya hay un token configurado en este cliente, lo elimino para no duplicar cabecera
            if (_http.DefaultRequestHeaders.Contains("X-Auth-Token"))
            {
                _http.DefaultRequestHeaders.Remove("X-Auth-Token");
            }

            //añado el token de autenticación en cabecera
            //si falla la inserción, lanzo error controlado
            if (!_http.DefaultRequestHeaders.TryAddWithoutValidation("X-Auth-Token", tokenApi))
            {
                throw new InvalidOperationException("No se pudo configurar la cabecera X-Auth-Token.");
            }
        }

        //OBTENER CLASIFICACIÓN
        //método GET - api/clasificacion
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            //llamo al helper para pedir la clasificación de forma segura
            var res = await PedirDatosApi("competitions/PD/standings", "clasificación");

            //si el helper ya trae error preparado, lo devuelvo directamente
            if (res.Error != null) return res.Error;

            try
            {
                //de la respuesta extraigo standings -> [0] -> table
                var tabla = res.Datos.GetProperty("standings")[0].GetProperty("table");

                //devuelvo solo la tabla al frontend
                return Ok(tabla);
            }
            catch (Exception)
            {
                //si la estructura no coincide con la esperada, devuelvo error controlado
                return StatusCode(502, new { error = "La respuesta de clasificación no trae la estructura esperada (standings/table)." });
            }
        }

        //OBTENER DATOS DE UN EQUIPO
        //método GET - api/clasificacion/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetEquipo(int id)
        {
            //valido que el id sea mayor de 0
            if (id <= 0)
            {
                //si no lo es, devuelvo error de validación
                return BadRequest(new { error = "El id del equipo debe ser mayor que 0." });
            }

            //llamo al helper para pedir el equipo por id
            var res = await PedirDatosApi($"teams/{id}", "equipos");

            //si viene error del helper, lo devuelvo tal cual
            if (res.Error != null) return res.Error;

            //si todo va bien, devuelvo el JSON completo del equipo
            return Ok(res.Datos);
        }

        //HELPER COMÚN PARA LLAMADAS HTTP EXTERNAS
        //centralizo aquí el try/catch para evitar repetir lógica en cada endpoint
        private async Task<RespuestaApi> PedirDatosApi(string ruta, string contexto)
        {
            try
            {
                //hago petición GET al proveedor externo y deserializo en dynamic
                var datos = await _http.GetFromJsonAsync<dynamic>(ruta);

                //si se obtuvo respuesta correcta, devuelvo datos sin error
                return new RespuestaApi { Datos = datos };
            }
            catch (HttpRequestException)
            {
                //error típico de conexión/red/HTTP externo
                //devuelvo 503 porque el problema está en servicio externo o conectividad
                return new RespuestaApi
                {
                    Error = StatusCode(503, new { error = $"No se pudo conectar con el proveedor de {contexto}." })
                };
            }
            catch (TaskCanceledException)
            {
                //error típico de timeout
                //devuelvo 504 para indicar tiempo de espera agotado
                return new RespuestaApi
                {
                    Error = StatusCode(504, new { error = $"La petición de {contexto} tardó demasiado." })
                };
            }
            catch (Exception)
            {
                //cualquier otro error no previsto
                //devuelvo 500 como error interno genérico
                return new RespuestaApi
                {
                    Error = StatusCode(500, new { error = $"Error interno al obtener datos de {contexto}." })
                };
            }
        }
    }
}