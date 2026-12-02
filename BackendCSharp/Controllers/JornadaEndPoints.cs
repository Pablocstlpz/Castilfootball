using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;

namespace Backend_CSharp.Controllers
{
    [ApiController]
    //ruta que tendrán en común todos los endpoints de este controlador
    [Route("api/jornada")]
    public class JornadaController : ControllerBase
    {
        private readonly HttpClient _http;

        //inyecto HttpClient para hacer las llamadas a la API externa
        public JornadaController(HttpClient http, IConfiguration config)
        {
            //configuro el HttpClient con la URL base y el token de autenticación
            _http = http;
            //la URL base y la cabecera salen de la configuración, igual que en el resto de la API
            _http.BaseAddress = new Uri(config["FootballApi:BaseUrl"] ?? "https://api.football-data.org/v4/");
            _http.DefaultRequestHeaders.Add(config["FootballApi:TokenHeader"] ?? "X-Auth-Token", config["FootballApi:ApiKey"]);
        }

        //OBTENER DATOS DE LA LIGA
        //método GET - api/jornada/actual
        //defino cómo acabará la ruta con "actual" para diferenciarlo del método que obtiene una jornada específica
        [HttpGet("actual")]
        public async Task<IActionResult> GetJornadaActual()
        {
            //averiguo jornada actual de la API
            //creo una variable para almacenar la información de la liga
            var infoLiga = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>("competitions/PD");
            //extraigo la jornada actual de la propiedad "currentSeason" -> "currentMatchday" que me da un entero
            int jornadaHoy = infoLiga.GetProperty("currentSeason").GetProperty("currentMatchday").GetInt32();

            //busco datos de la jornada recibida en el entero
            //uso el mismo endpoint que en el método anterior pero con la jornada actual
            var dataPartidos = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>($"competitions/PD/matches?matchday={jornadaHoy}");

            //obtengo solo los partidos "matches" de la respuesta anterior (la de la jornada actual)
            var soloPartidos = dataPartidos.GetProperty("matches");

            //compruebo si han finalizado los partidos
            //booleano iniciado a true
            bool todosTerminados = true;
            //recorro los partidos
            foreach (var partido in soloPartidos.EnumerateArray())
            {
                //saco el estado del partido que se recorre
                var status = partido.GetProperty("status").GetString();
                //comparo si es "FINISHED"
                if (status != "FINISHED")
                {
                    //si lo es, cambio el booleano a false
                    todosTerminados = false;
                    //salgo del bucle porque no hace falta seguir comprobando
                    break;
                }
            }

            //si están terminados, busco los datos de la siguiente jornada
            if (todosTerminados)
            {
                //+1 a la jornada actual guardada
                jornadaHoy++;
                //petición a la API con la jornada siguiente
                var dataPartidosSiguiente = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>($"competitions/PD/matches?matchday={jornadaHoy}");
                //extraigo solo los partidos "matches" de la respuesta (la de la jornada siguiente)
                soloPartidos = dataPartidosSiguiente.GetProperty("matches");
            }

            //devuelvo la lista de partidos
            return Ok(soloPartidos);
        }

        //OBTENER PARTIDOS DE UNA JORNADA ESPECÍFICA
        //método GET - api/jornada/{matchday}
        //defino el dato que recibo en la ruta entre llaves, en este caso un entero llamado matchday
        [HttpGet("{matchday}")]
        //recibo el entero matchday en el método para usarlo en la petición a la API
        public async Task<IActionResult> GetJornadaEspecifica(int matchday)
        {
            //hago petición a la API con la jornada en específico
            var dataPartidos = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>($"competitions/PD/matches?matchday={matchday}");

            //extraigo solo los partidos "matches" de la respuesta
            var soloPartidos = dataPartidos.GetProperty("matches");

            //devuelvo la lista de partidos
            return Ok(soloPartidos);
        }

        //OBTENER PARTIDO POR ID
        //Método GET - api/jornada/partido/{id}
        //defino la ruta con "partido" para diferenciarlo de los otros métodos y el id entre llaves para recibirlo como parámetro
        [HttpGet("partido/{id}")]
        //recibo el id del partido en el método para usarlo en la petición a la API
        public async Task<IActionResult> GetDetallePartido(int id)
        {
            try
            {
                //llamo al endpoint de la API que me da los datos de un partido concreto con su id
                var partido = await _http.GetFromJsonAsync<System.Text.Json.JsonElement>($"matches/{id}");

                //la respuesta ya es el partido, así que devuelvo directamente el resultado
                return Ok(partido);
            }
            catch (HttpRequestException)
            {
                //controlo error en caso de que no se encuentre el partido con el id o haya algún otro error en la petición
                //no devuelvo ex.Message: puede contener detalles internos de la petición
                return NotFound(new { message = $"No se encontró el partido con ID {id}" });
            }
        }
    }
}