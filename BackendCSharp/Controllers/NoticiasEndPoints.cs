using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Backend_CSharp.Data;
using Backend_CSharp.Models;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity.Data;

namespace Backend_CSharp.Controllers;

[ApiController]
//ruta que tendrán en común todos los endpoints de este controlador
[Route("/api/noticias")]
public class NoticiasController : ControllerBase
{
    //acceso a la tabla "noticias" de MongoDB a través del servicio MongoDbService
    private readonly IMongoCollection<Noticia> _noticias;

    public NoticiasController(MongoDbService mongo)
    {
        //le pedimos al servicio la tabla "noticias" usando el modelo Noticias
        _noticias = mongo.GetCollection<Noticia>("noticias");
    }

    //LISTAR TODAS LAS NOTICIAS
    //método GET - /api/noticias
    [HttpGet]
    public async Task<ActionResult<List<Noticia>>> Get()
    {
        //recojo todas las noticias de la tabla Noticias,
        //el filtro es _ => true para que no filtre nada y me devuelva todas las noticias
        var noticias = await _noticias.Find(_ => true).ToListAsync();

        //valido que haya noticias, si no hay devuelvo un mensaje de que no hay noticias registradas
        if (noticias.Count == 0) return NotFound("No hay noticias registradas");

        //devuelvo la lista de noticias
        return Ok(noticias);

    }

    //OBTENER NOTICIA POR ID
    //método GET - /api/noticias/{id}
    [HttpGet("{id}")]
    //recibo el id de la noticia por la url
    public async Task<ActionResult<Noticia>> Get(string id)
    {
        //busco la noticia por su id, si no lo encuentra guardo null
        var noticia = await _noticias.Find(u => u.Id == id).FirstOrDefaultAsync();

        //si la noticia es null, devuelvo un mensaje de que no se encontró la noticia
        if (noticia == null) return NotFound("Noticia no encontrado");

        //si la encuentra, la devuelvo
        return Ok(noticia);
    }
}