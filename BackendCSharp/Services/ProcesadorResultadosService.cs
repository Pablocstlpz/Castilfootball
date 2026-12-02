using Backend_CSharp.Data;
using Backend_CSharp.Models;
using MongoDB.Driver;
using System.Linq.Expressions;

namespace Backend_CSharp.Services;

//PROCESADOR DE RESULTADOS
//puntúa las porras de los partidos que ya han terminado y actualiza las estadísticas
//de cada usuario (puntos, porras, acertadas y falladas)
public class ProcesadorResultadosService
{
    private readonly IMongoCollection<Porra> _porras;
    private readonly IMongoCollection<Usuario> _usuarios;
    private readonly FootballDataService _football;
    private readonly ILogger<ProcesadorResultadosService> _logger;

    public ProcesadorResultadosService(
        MongoDbService mongo,
        FootballDataService football,
        ILogger<ProcesadorResultadosService> logger)
    {
        _porras = mongo.GetCollection<Porra>("porras");
        _usuarios = mongo.GetCollection<Usuario>("usuarios");
        _football = football;
        _logger = logger;
    }

    //devuelve cuántas porras se han puntuado en esta pasada
    public async Task<int> ProcesarAsync(CancellationToken ct)
    {
        //partidos que tienen alguna porra sin procesar
        var partidosPendientes = await (await _porras.DistinctAsync(
            p => p.PartidoId, p => !p.Procesada, cancellationToken: ct)).ToListAsync(ct);

        //si no hay nada pendiente no gasto ninguna petición a la API
        if (partidosPendientes.Count == 0)
        {
            return 0;
        }

        var pendientes = partidosPendientes.ToHashSet();
        var terminados = await _football.ObtenerPartidosTerminadosAsync(ct);
        var procesadas = 0;

        foreach (var resultado in terminados.Where(r => pendientes.Contains(r.Id)))
        {
            procesadas += await ProcesarPartidoAsync(resultado, ct);
        }

        if (procesadas > 0)
        {
            _logger.LogInformation("Puntuadas {Procesadas} porras", procesadas);
        }

        return procesadas;
    }

    private async Task<int> ProcesarPartidoAsync(ResultadoPartido resultado, CancellationToken ct)
    {
        var porras = await _porras.Find(p => p.PartidoId == resultado.Id && !p.Procesada).ToListAsync(ct);
        var procesadas = 0;

        foreach (var porra in porras)
        {
            var puntos = Puntuacion.Calcular(porra.GolesHome, porra.GolesAway, resultado.GolesHome, resultado.GolesAway);

            //marco la porra solo si sigue sin procesar: si otra pasada se adelanta,
            //ModifiedCount es 0 y no sumo los puntos dos veces
            var marcada = await _porras.UpdateOneAsync(
                p => p.Id == porra.Id && !p.Procesada,
                Builders<Porra>.Update
                    .Set(p => p.Procesada, true)
                    .Set(p => p.PuntosGanados, puntos),
                cancellationToken: ct);

            if (marcada.ModifiedCount == 0)
            {
                continue;
            }

            //acertada = pleno o signo (así desempata el ranking); fallada = 0 puntos
            Expression<Func<Usuario, int>> contador = puntos > 0 ? u => u.Acertadas : u => u.Falladas;
            var estadisticas = Builders<Usuario>.Update
                .Inc(u => u.Puntos, puntos)
                .Inc(u => u.Porras, 1)
                .Inc(contador, 1);

            await _usuarios.UpdateOneAsync(u => u.Id == porra.UsuarioId, estadisticas, cancellationToken: ct);
            procesadas++;
        }

        return procesadas;
    }
}
