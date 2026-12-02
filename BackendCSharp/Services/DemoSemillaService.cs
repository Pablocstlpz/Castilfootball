using Backend_CSharp.Data;
using Backend_CSharp.Models;
using MongoDB.Driver;

namespace Backend_CSharp.Services;

//DATOS DE LA DEMO
//borra todo y deja la base de datos en un estado conocido: dos cuentas de prueba,
//varios jugadores con porras ya puntuadas sobre partidos reales terminados,
//comentarios y noticias. Los ids de usuario son fijos para que un token emitido
//antes del reinicio siga apuntando a un usuario que existe.
public class DemoSemillaService
{
    public const string PasswordDemo = "Demo2026!";

    //cuentas con las que entra el visitante (se muestran en la pantalla de login)
    public static readonly (string Id, string Nombre, string Email)[] CuentasDemo =
    [
        ("64d000000000000000000001", "Visitante Demo", "demo@castilfootball.local"),
        ("64d000000000000000000002", "Invitado", "invitado@castilfootball.local"),
    ];

    //jugadores ficticios para que el ranking no esté vacío (sin contraseña utilizable)
    private static readonly (string Id, string Nombre)[] Jugadores =
    [
        ("64d000000000000000000011", "Lucía M."),
        ("64d000000000000000000012", "Javi R."),
        ("64d000000000000000000013", "Marta G."),
        ("64d000000000000000000014", "Dani P."),
        ("64d000000000000000000015", "Sergio L."),
        ("64d000000000000000000016", "Paula T."),
        ("64d000000000000000000017", "Andrés C."),
        ("64d000000000000000000018", "Nerea V."),
    ];

    private static readonly string[] Comentarios =
    [
        "¡Vaya partido! No me esperaba ese resultado.",
        "Con ese marcador he clavado el pleno 😎",
        "El segundo tiempo fue otra historia.",
        "Esta jornada me ha destrozado la porra...",
    ];

    //cuántos partidos terminados se usan para las porras de ejemplo
    private const int PartidosSemilla = 12;

    private readonly MongoDbService _mongo;
    private readonly FootballDataService _football;
    private readonly ILogger<DemoSemillaService> _logger;

    public DemoSemillaService(MongoDbService mongo, FootballDataService football, ILogger<DemoSemillaService> logger)
    {
        _mongo = mongo;
        _football = football;
        _logger = logger;
    }

    public async Task ReiniciarAsync(CancellationToken ct)
    {
        var usuarios = _mongo.GetCollection<Usuario>("usuarios");
        var porras = _mongo.GetCollection<Porra>("porras");
        var mensajes = _mongo.GetCollection<Mensaje>("mensajes");
        var noticias = _mongo.GetCollection<Noticia>("noticias");

        //partidos reales terminados; si la API falla, la demo arranca igual sin porras
        IReadOnlyList<ResultadoPartido> partidos = [];
        try
        {
            partidos = (await _football.ObtenerPartidosTerminadosAsync(ct))
                .OrderByDescending(p => p.FechaUtc)
                .Take(PartidosSemilla)
                .ToList();
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Demo sin porras de ejemplo: no se pudieron leer los partidos");
        }

        var nuevosUsuarios = CrearUsuarios();
        var nuevasPorras = CrearPorras(nuevosUsuarios, partidos);

        await usuarios.DeleteManyAsync(_ => true, ct);
        await porras.DeleteManyAsync(_ => true, ct);
        await mensajes.DeleteManyAsync(_ => true, ct);
        await noticias.DeleteManyAsync(_ => true, ct);
        await _mongo.GetCollection<RegistroPendiente>("registros_pendientes").DeleteManyAsync(_ => true, ct);

        await usuarios.InsertManyAsync(nuevosUsuarios, cancellationToken: ct);
        if (nuevasPorras.Count > 0)
        {
            await porras.InsertManyAsync(nuevasPorras, cancellationToken: ct);
            await mensajes.InsertManyAsync(CrearMensajes(nuevosUsuarios, partidos), cancellationToken: ct);
        }
        await noticias.InsertManyAsync(CrearNoticias(), cancellationToken: ct);

        _logger.LogInformation("Demo reiniciada: {Usuarios} usuarios, {Porras} porras", nuevosUsuarios.Count, nuevasPorras.Count);
    }

    private static List<Usuario> CrearUsuarios()
    {
        var hashDemo = BCrypt.Net.BCrypt.HashPassword(PasswordDemo);
        var lista = CuentasDemo
            .Select(c => new Usuario { Id = c.Id, Nombre = c.Nombre, Email = c.Email, Password = hashDemo, EmailVerificado = true })
            .ToList();

        //los jugadores ficticios tienen una contraseña aleatoria que nadie conoce
        lista.AddRange(Jugadores.Select(j => new Usuario
        {
            Id = j.Id,
            Nombre = j.Nombre,
            Email = $"jugador-{j.Id[^2..]}@castilfootball.local",
            Password = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N")),
            EmailVerificado = true,
        }));

        return lista;
    }

    //porras ya puntuadas: cada usuario pronostica la mayoría de los partidos, con una
    //mezcla de plenos, signos y fallos. La semilla del Random es fija: mismos datos en
    //cada reinicio mientras los partidos sean los mismos
    private static List<Porra> CrearPorras(List<Usuario> usuarios, IReadOnlyList<ResultadoPartido> partidos)
    {
        var lista = new List<Porra>();

        for (var u = 0; u < usuarios.Count; u++)
        {
            var usuario = usuarios[u];
            var azar = new Random(1000 + u);

            foreach (var partido in partidos)
            {
                if (azar.NextDouble() < 0.2)
                {
                    continue;
                }

                var (golesHome, golesAway) = Pronostico(azar, partido);
                var puntos = Puntuacion.Calcular(golesHome, golesAway, partido.GolesHome, partido.GolesAway);

                lista.Add(new Porra
                {
                    UsuarioId = usuario.Id!,
                    PartidoId = partido.Id,
                    Equipos = new Equipos
                    {
                        Home = new EquipoInfo { Nombre = partido.Home.Nombre, EscudoUrl = partido.Home.Escudo },
                        Away = new EquipoInfo { Nombre = partido.Away.Nombre, EscudoUrl = partido.Away.Escudo },
                    },
                    GolesHome = golesHome,
                    GolesAway = golesAway,
                    FechaPorra = partido.FechaUtc.AddHours(-azar.Next(2, 48)).ToString("o"),
                    Procesada = true,
                    PuntosGanados = puntos,
                });

                usuario.Puntos += puntos;
                usuario.Porras++;
                if (puntos > 0) usuario.Acertadas++; else usuario.Falladas++;
            }
        }

        return lista;
    }

    //15 % pleno, 35 % mismo signo con otro marcador y el resto al azar
    private static (int Home, int Away) Pronostico(Random azar, ResultadoPartido real)
    {
        var tirada = azar.NextDouble();
        if (tirada < 0.15)
        {
            return (real.GolesHome, real.GolesAway);
        }

        if (tirada < 0.5)
        {
            var signo = Math.Sign(real.GolesHome - real.GolesAway);
            var menor = azar.Next(0, 2);
            var diferencia = azar.Next(1, 3);
            return signo switch
            {
                > 0 => (menor + diferencia, menor),
                < 0 => (menor, menor + diferencia),
                _ => (real.GolesHome == menor ? menor + 1 : menor, real.GolesHome == menor ? menor + 1 : menor),
            };
        }

        return (azar.Next(0, 4), azar.Next(0, 3));
    }

    private static List<Mensaje> CrearMensajes(List<Usuario> usuarios, IReadOnlyList<ResultadoPartido> partidos)
    {
        var lista = new List<Mensaje>();
        foreach (var (partido, p) in partidos.Take(2).Select((partido, p) => (partido, p)))
        {
            for (var i = 0; i < 3; i++)
            {
                var autor = usuarios[2 + ((p * 3 + i) % (usuarios.Count - 2))];
                lista.Add(new Mensaje
                {
                    PartidoId = partido.Id,
                    UsuarioId = autor.Id!,
                    NombreUsuario = autor.Nombre,
                    ImagenPerfil = string.Empty,
                    Texto = Comentarios[(p * 3 + i) % Comentarios.Length],
                    Fecha = partido.FechaUtc.AddHours(2).AddMinutes(i * 7),
                });
            }
        }

        return lista;
    }

    //noticias del propio proyecto (no son noticias reales de fútbol)
    private static List<Noticia> CrearNoticias()
    {
        var hoy = DateTime.UtcNow.ToString("yyyy-MM-dd");
        return
        [
            new Noticia
            {
                Titulo = "Bienvenido a la demo de CastilFootball",
                Resumen = "Entra con una cuenta de prueba, haz tus porras y mira cómo se mueve el ranking.",
                Contenido = "Esta es una versión de demostración. Puedes entrar con las cuentas de prueba que aparecen en la pantalla de inicio de sesión, pronosticar los partidos de la jornada y comentar cada partido. Los datos se reinician cada hora en punto, así que puedes probar todo sin miedo a romper nada.",
                ImagenUrl = "/img/noticias/bienvenida.svg",
                Categoria = "Demo",
                FechaPublicacion = hoy,
                Autor = "CastilFootball",
            },
            new Noticia
            {
                Titulo = "Así se puntúan las porras",
                Resumen = "3 puntos por clavar el marcador y 1 por acertar quién gana o si hay empate.",
                Contenido = "Cuando termina un partido, el servidor lee el resultado oficial y puntúa todas las porras de ese partido: 3 puntos por el marcador exacto y 1 por acertar el signo (victoria local, empate o victoria visitante). El ranking ordena por puntos y desempata por número de aciertos. Los pronósticos se cierran en cuanto empieza el partido.",
                ImagenUrl = "/img/noticias/puntuacion.svg",
                Categoria = "Reglas",
                FechaPublicacion = hoy,
                Autor = "CastilFootball",
            },
            new Noticia
            {
                Titulo = "Datos reales de LaLiga",
                Resumen = "Jornadas, resultados y clasificación llegan desde una API externa.",
                Contenido = "Los partidos, los resultados, la clasificación y las fichas de los equipos se obtienen de football-data.org. Las porras de ejemplo de esta demo están hechas sobre partidos reales ya jugados.",
                ImagenUrl = "/img/noticias/datos.svg",
                Categoria = "Proyecto",
                FechaPublicacion = hoy,
                Autor = "CastilFootball",
            },
        ];
    }
}
