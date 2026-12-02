using System.Net;
using Backend_CSharp.Models;
using MongoDB.Driver;

namespace BackendCSharp.Tests;

[Collection("api")]
public class PorrasTests(ApiDePrueba api)
{
    private static int _siguientePartido = 1000;

    // cada prueba con sus propios partidos (el servicio los guarda en caché)
    private static int NuevoPartido() => Interlocked.Increment(ref _siguientePartido);

    private int PartidoAbierto()
    {
        var id = NuevoPartido();
        api.Football.Partido(id, DateTime.UtcNow.AddDays(1), "TIMED");
        return id;
    }

    private int PartidoEmpezado()
    {
        var id = NuevoPartido();
        api.Football.Partido(id, DateTime.UtcNow.AddMinutes(-20), "IN_PLAY");
        return id;
    }

    // una porra guardada directamente en la BD, como si se hubiera creado antes
    private async Task<Porra> PorraGuardadaAsync(Usuario usuario, int partidoId)
    {
        var porra = new Porra
        {
            UsuarioId = usuario.Id!,
            PartidoId = partidoId,
            Equipos = new Equipos
            {
                Home = new EquipoInfo { Nombre = "Local", EscudoUrl = "x" },
                Away = new EquipoInfo { Nombre = "Visitante", EscudoUrl = "y" },
            },
            GolesHome = 1,
            GolesAway = 0,
            FechaPorra = DateTime.UtcNow.ToString("o"),
        };
        await api.Porras.InsertOneAsync(porra);
        return porra;
    }

    [Fact]
    public async Task Crea_la_porra_si_el_partido_no_ha_empezado()
    {
        var usuario = await api.CrearUsuarioAsync();
        var partido = PartidoAbierto();

        var (status, _) = await api.PeticionAsync(HttpMethod.Post, "/api/porras", usuario, ApiDePrueba.CuerpoPorra(partido, 2, 1));

        Assert.Equal(HttpStatusCode.OK, status);
        var guardada = await api.Porras.Find(p => p.UsuarioId == usuario.Id && p.PartidoId == partido).SingleAsync();
        Assert.Equal((2, 1), (guardada.GolesHome, guardada.GolesAway));
        Assert.False(guardada.Procesada);
    }

    [Fact]
    public async Task Sin_token_responde_401()
    {
        var (status, _) = await api.PeticionAsync(HttpMethod.Post, "/api/porras", null, ApiDePrueba.CuerpoPorra(PartidoAbierto(), 1, 0));

        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    [Fact]
    public async Task No_admite_porras_de_un_partido_empezado()
    {
        var usuario = await api.CrearUsuarioAsync();
        var partido = PartidoEmpezado();

        var (status, datos) = await api.PeticionAsync(HttpMethod.Post, "/api/porras", usuario, ApiDePrueba.CuerpoPorra(partido, 1, 0));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Equal("PARTIDO_CERRADO", datos?["tipo"]?.GetValue<string>());
        Assert.Equal(0, await api.Porras.CountDocumentsAsync(p => p.PartidoId == partido));
    }

    [Fact]
    public async Task No_admite_porras_de_un_partido_que_no_existe()
    {
        var usuario = await api.CrearUsuarioAsync();

        var (status, datos) = await api.PeticionAsync(HttpMethod.Post, "/api/porras", usuario, ApiDePrueba.CuerpoPorra(NuevoPartido(), 1, 0));

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("REFERENCIA_INVALIDA", datos?["tipo"]?.GetValue<string>());
    }

    [Fact]
    public async Task No_deja_editar_la_porra_cuando_el_partido_ha_empezado()
    {
        var usuario = await api.CrearUsuarioAsync();
        var porra = await PorraGuardadaAsync(usuario, PartidoEmpezado());

        var (status, _) = await api.PeticionAsync(HttpMethod.Put, $"/api/porras/{porra.Id}", usuario, ApiDePrueba.CuerpoPorra(porra.PartidoId, 5, 5));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        var guardada = await api.Porras.Find(p => p.Id == porra.Id).SingleAsync();
        Assert.Equal((1, 0), (guardada.GolesHome, guardada.GolesAway));
    }

    [Fact]
    public async Task La_porra_de_otro_usuario_responde_404_y_no_cambia()
    {
        var duenio = await api.CrearUsuarioAsync();
        var otro = await api.CrearUsuarioAsync();
        var porra = await PorraGuardadaAsync(duenio, PartidoAbierto());

        var (status, _) = await api.PeticionAsync(HttpMethod.Put, $"/api/porras/{porra.Id}", otro, ApiDePrueba.CuerpoPorra(porra.PartidoId, 3, 3));

        Assert.Equal(HttpStatusCode.NotFound, status);
        var guardada = await api.Porras.Find(p => p.Id == porra.Id).SingleAsync();
        Assert.Equal((1, 0), (guardada.GolesHome, guardada.GolesAway));
    }

    [Fact]
    public async Task El_historial_de_otro_usuario_responde_404()
    {
        var duenio = await api.CrearUsuarioAsync();
        var otro = await api.CrearUsuarioAsync();
        await PorraGuardadaAsync(duenio, PartidoAbierto());

        var (status, _) = await api.PeticionAsync(HttpMethod.Get, $"/api/porras/usuario/{duenio.Id}", otro);

        Assert.Equal(HttpStatusCode.NotFound, status);
    }
}
