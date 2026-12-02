namespace Backend_CSharp.Services;

//REINICIO PERIÓDICO DE LA DEMO
//solo se registra con Demo:Activo = true. Siembra los datos al arrancar y después
//los reinicia cada Demo:ReinicioMinutos (60 por defecto), alineado con el reloj:
//con 60 minutos, a cada hora en punto (UTC).
public class DemoReinicioWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<DemoReinicioWorker> _logger;
    private readonly TimeSpan _intervalo;

    public DemoReinicioWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<DemoReinicioWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;
        _intervalo = TimeSpan.FromMinutes(Math.Max(5, config.GetValue("Demo:ReinicioMinutos", 60)));
    }

    //tiempo que falta hasta el siguiente múltiplo del intervalo
    public static TimeSpan HastaElSiguienteReinicio(DateTime ahoraUtc, TimeSpan intervalo)
    {
        var transcurrido = ahoraUtc.Ticks % intervalo.Ticks;
        return TimeSpan.FromTicks(intervalo.Ticks - transcurrido);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<DemoSemillaService>().ReiniciarAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "No se pudo reiniciar la demo");
            }

            await Task.Delay(HastaElSiguienteReinicio(DateTime.UtcNow, _intervalo), stoppingToken);
        }
    }
}
