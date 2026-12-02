using System.Net;
using Backend_CSharp.Models;
using Backend_CSharp.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;

namespace BackendCSharp.Tests;

[Collection("api")]
public class DemoTests(ApiDePrueba api)
{
    private async Task ReiniciarAsync()
    {
        using var scope = api.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DemoSemillaService>().ReiniciarAsync(CancellationToken.None);
    }

    // activa el modo demo solo durante la prueba (el filtro lee la configuración en cada petición)
    private async Task ConDemoActivaAsync(Func<Task> prueba)
    {
        var config = api.Services.GetRequiredService<IConfiguration>();
        config["Demo:Activo"] = "true";
        try
        {
            await prueba();
        }
        finally
        {
            config["Demo:Activo"] = "false";
        }
    }

    [Fact]
    public async Task La_semilla_deja_cuentas_de_prueba_que_pueden_entrar()
    {
        await ReiniciarAsync();

        var (email, password) = (DemoSemillaService.CuentasDemo[0].Email, DemoSemillaService.PasswordDemo);
        var (status, datos) = await api.PeticionAsync(HttpMethod.Post, "/api/usuarios/login", cuerpo: new { email, password });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.NotNull(datos);
    }

    [Fact]
    public async Task La_semilla_crea_porras_puntuadas_coherentes_con_las_estadisticas()
    {
        var partido = 9001;
        api.Football.Partido(partido, DateTime.UtcNow.AddDays(-1), "FINISHED", 2, 0);

        await ReiniciarAsync();

        var porras = await api.Porras.Find(_ => true).ToListAsync();
        Assert.NotEmpty(porras);
        Assert.All(porras, p => Assert.True(p.Procesada));

        // los puntos de cada usuario son la suma de los de sus porras
        var usuarios = await api.Usuarios.Find(_ => true).ToListAsync();
        foreach (var usuario in usuarios)
        {
            var suyas = porras.Where(p => p.UsuarioId == usuario.Id).ToList();
            Assert.Equal(suyas.Sum(p => p.PuntosGanados), usuario.Puntos);
            Assert.Equal(suyas.Count, usuario.Porras);
            Assert.Equal(usuario.Porras, usuario.Acertadas + usuario.Falladas);
        }
    }

    [Fact]
    public async Task Reiniciar_borra_lo_que_hicieron_los_visitantes()
    {
        await ReiniciarAsync();
        var intruso = await api.CrearUsuarioAsync();

        await ReiniciarAsync();

        Assert.Equal(0, await api.Usuarios.CountDocumentsAsync(u => u.Id == intruso.Id));
        Assert.True(await api.Usuarios.CountDocumentsAsync(u => u.Id == DemoSemillaService.CuentasDemo[0].Id) == 1);
    }

    [Fact]
    public async Task En_la_demo_no_se_pueden_crear_cuentas()
    {
        await ConDemoActivaAsync(async () =>
        {
            var (status, datos) = await api.PeticionAsync(HttpMethod.Post, "/api/usuarios",
                cuerpo: new { name = "Nuevo", email = "nuevo@prueba.test", password = "Clave2026!" });

            Assert.Equal(HttpStatusCode.Forbidden, status);
            Assert.Equal("DEMO", datos?["tipo"]?.GetValue<string>());
        });
    }

    [Fact]
    public async Task En_la_demo_no_se_puede_cambiar_la_contrasena()
    {
        var usuario = await api.CrearUsuarioAsync();

        await ConDemoActivaAsync(async () =>
        {
            var (status, _) = await api.PeticionAsync(HttpMethod.Put, $"/api/usuarios/password/{usuario.Id}", usuario,
                new { currentPassword = ApiDePrueba.PasswordUsuario, nuevaPassword = "Otra2026!" });

            Assert.Equal(HttpStatusCode.Forbidden, status);
        });
    }

    [Fact]
    public async Task Fuera_de_la_demo_el_bloqueo_no_actua()
    {
        var usuario = await api.CrearUsuarioAsync();

        // con la demo apagada la petición llega al controlador, que cambia la contraseña
        var (status, _) = await api.PeticionAsync(HttpMethod.Put, $"/api/usuarios/password/{usuario.Id}", usuario,
            new { currentPassword = ApiDePrueba.PasswordUsuario, nuevaPassword = "Otra2026!" });

        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Theory]
    [InlineData(10, 30, 0, 30)]   // 10:30 -> faltan 30 min para las 11:00
    [InlineData(10, 0, 0, 60)]    // en punto -> el siguiente es dentro de una hora
    [InlineData(10, 59, 30, 0.5)] // 10:59:30 -> medio minuto
    public void El_reinicio_cae_en_la_hora_en_punto(int hora, int minuto, int segundo, double minutosEsperados)
    {
        var ahora = new DateTime(2026, 12, 2, hora, minuto, segundo, DateTimeKind.Utc);

        var falta = DemoReinicioWorker.HastaElSiguienteReinicio(ahora, TimeSpan.FromMinutes(60));

        Assert.Equal(TimeSpan.FromMinutes(minutosEsperados), falta);
    }
}
