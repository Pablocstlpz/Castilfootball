using Backend_CSharp.Models;
using Backend_CSharp.Services;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace BackendCSharp.Tests;

[Collection("api")]
public class ProcesadorResultadosTests(ApiDePrueba api)
{
    private static int _siguientePartido = 5000;

    private async Task<int> ProcesarAsync()
    {
        using var scope = api.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ProcesadorResultadosService>().ProcesarAsync(CancellationToken.None);
    }

    private async Task<Porra> PorraAsync(Usuario usuario, int partidoId, int golesHome, int golesAway)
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
            GolesHome = golesHome,
            GolesAway = golesAway,
            FechaPorra = DateTime.UtcNow.ToString("o"),
        };
        await api.Porras.InsertOneAsync(porra);
        return porra;
    }

    private Task<Usuario> RecargarAsync(Usuario usuario) =>
        api.Usuarios.Find(u => u.Id == usuario.Id).SingleAsync();

    private Task<Porra> RecargarAsync(Porra porra) =>
        api.Porras.Find(p => p.Id == porra.Id).SingleAsync();

    [Fact]
    public async Task Puntua_las_porras_de_un_partido_terminado_y_actualiza_las_estadisticas()
    {
        var partido = Interlocked.Increment(ref _siguientePartido);
        api.Football.Partido(partido, DateTime.UtcNow.AddHours(-3), "FINISHED", 2, 1);

        var pleno = await api.CrearUsuarioAsync();
        var signo = await api.CrearUsuarioAsync();
        var fallo = await api.CrearUsuarioAsync();
        var porraPleno = await PorraAsync(pleno, partido, 2, 1);
        var porraSigno = await PorraAsync(signo, partido, 1, 0);
        var porraFallo = await PorraAsync(fallo, partido, 0, 0);

        await ProcesarAsync();

        Assert.Equal((true, 3), ((await RecargarAsync(porraPleno)).Procesada, (await RecargarAsync(porraPleno)).PuntosGanados));
        Assert.Equal(1, (await RecargarAsync(porraSigno)).PuntosGanados);
        Assert.Equal(0, (await RecargarAsync(porraFallo)).PuntosGanados);

        var p = await RecargarAsync(pleno);
        Assert.Equal((3, 1, 1, 0), (p.Puntos, p.Porras, p.Acertadas, p.Falladas));
        var s = await RecargarAsync(signo);
        Assert.Equal((1, 1, 1, 0), (s.Puntos, s.Porras, s.Acertadas, s.Falladas));
        var f = await RecargarAsync(fallo);
        Assert.Equal((0, 1, 0, 1), (f.Puntos, f.Porras, f.Acertadas, f.Falladas));
    }

    [Fact]
    public async Task Procesar_dos_veces_no_suma_los_puntos_dos_veces()
    {
        var partido = Interlocked.Increment(ref _siguientePartido);
        api.Football.Partido(partido, DateTime.UtcNow.AddHours(-3), "FINISHED", 1, 1);
        var usuario = await api.CrearUsuarioAsync();
        await PorraAsync(usuario, partido, 1, 1);

        await ProcesarAsync();
        await ProcesarAsync();

        var u = await RecargarAsync(usuario);
        Assert.Equal((3, 1, 1), (u.Puntos, u.Porras, u.Acertadas));
    }

    [Fact]
    public async Task Deja_pendientes_las_porras_de_partidos_sin_terminar()
    {
        var partido = Interlocked.Increment(ref _siguientePartido);
        api.Football.Partido(partido, DateTime.UtcNow.AddMinutes(-30), "IN_PLAY");
        var usuario = await api.CrearUsuarioAsync();
        var porra = await PorraAsync(usuario, partido, 1, 0);

        await ProcesarAsync();

        Assert.False((await RecargarAsync(porra)).Procesada);
        Assert.Equal(0, (await RecargarAsync(usuario)).Puntos);
    }
}
