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
    private readonly IMongoCollection<Noticia> _noticias;

    public NoticiasController(MongoDbService mongo)
    {
        _noticias = mongo.GetCollection<Noticia>("noticias");
    }

    //LISTAR TODAS LAS NOTICIAS
    //método GET - /api/noticias
    [HttpGet]
    public async Task<ActionResult<List<Noticia>>> Get()
    {
        var noticias = await _noticias.Find(_ => true).ToListAsync();

        //valido que haya noticias, si no hay devuelvo un mensaje de que no hay noticias registradas
        if (noticias.Count == 0) return NotFound("No hay noticias registradas");

        return Ok(noticias);

    }

    //OBTENER NOTICIA POR ID
    //método GET - /api/noticias/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<Noticia>> Get(string id)
    {
        var noticia = await _noticias.Find(u => u.Id == id).FirstOrDefaultAsync();

        //si la noticia es null, devuelvo un mensaje de que no se encontró la noticia
        if (noticia == null) return NotFound("Noticia no encontrado");

        return Ok(noticia);
    }
}