namespace Backend_CSharp.Services;

//TRABAJO EN SEGUNDO PLANO
//cada X minutos (Puntuacion:IntervaloMinutos, 10 por defecto) puntúa las porras
//de los partidos terminados. Un fallo de la API externa no tumba la aplicación:
//se registra y se reintenta en la siguiente pasada.
public class ProcesadorResultadosWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ProcesadorResultadosWorker> _logger;
    private readonly TimeSpan _intervalo;

    public ProcesadorResultadosWorker(
        IServiceScopeFactory scopes,
        IConfiguration config,
        ILogger<ProcesadorResultadosWorker> logger)
    {
        _scopes = scopes;
        _logger = logger;

        var minutos = config.GetValue("Puntuacion:IntervaloMinutos", 10);
        _intervalo = TimeSpan.FromMinutes(Math.Max(1, minutos));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(_intervalo);

        //primera pasada al arrancar y después una por intervalo
        do
        {
            try
            {
                //el cliente HTTP tipado es transitorio: creo un ámbito por pasada
                using var scope = _scopes.CreateScope();
                var procesador = scope.ServiceProvider.GetRequiredService<ProcesadorResultadosService>();
                await procesador.ProcesarAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error al procesar los resultados; se reintentará en {Intervalo}", _intervalo);
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }
}
