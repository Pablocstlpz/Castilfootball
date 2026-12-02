using MongoDB.Bson;
using MongoDB.Driver;

namespace Backend_CSharp.Data;

public class MongoDbService
{
    private readonly IMongoDatabase _db;

    public MongoDbService(IConfiguration config)
    {
        //cojo el connection string desde configuración para no dejarlo fijo en código
        var connectionString = config.GetConnectionString("MongoDb");
        //si viene vacío
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            //lanzo un error claro al arrancar para que el desarrollador sepa que falta configurar esto
            throw new InvalidOperationException("Falta configurar ConnectionStrings:MongoDb en appsettings o user-secrets.");
        }

        //leo desde la configuración el nombre de la base de datos
        var databaseName = config["MongoDbSettings:DatabaseName"];
        //si viene vacío
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            //lanzo un warning controlado al arrancar para avisar de que se usará el nombre por defecto
            databaseName = "MiProyectoDB";
        }

        //creo el cliente que se conecta a MongoDB
        var client = new MongoClient(connectionString);

        //conecto a la base de datos que se ha configurado o al nombre por defecto
        _db = client.GetDatabase(databaseName);
    }

    // EL MÉTODO GENÉRICO: 
    // se usa desde los controladores para obtener cualquier colección:
    // basta con pasarle el modelo <T> y el nombre de la colección.
    public IMongoCollection<T> GetCollection<T>(string name)
    {
        return _db.GetCollection<T>(name);
    }

    //CREAR ÍNDICES AL ARRANCAR
    //si ya hay datos duplicados el índice no se puede crear: lo registro y la app arranca igual
    public async Task CrearIndicesAsync(ILogger logger)
    {
        var indices = new (string Coleccion, CreateIndexModel<BsonDocument> Indice)[]
        {
            ("usuarios", new CreateIndexModel<BsonDocument>(
                Builders<BsonDocument>.IndexKeys.Ascending("Email"),
                new CreateIndexOptions { Unique = true, Name = "email_unico" })),
            ("porras", new CreateIndexModel<BsonDocument>(
                Builders<BsonDocument>.IndexKeys.Ascending("UsuarioId").Ascending("PartidoId"),
                new CreateIndexOptions { Unique = true, Name = "porra_unica_por_partido" })),
            ("porras", new CreateIndexModel<BsonDocument>(
                Builders<BsonDocument>.IndexKeys.Ascending("Procesada").Ascending("PartidoId"),
                new CreateIndexOptions { Name = "pendientes_por_partido" }))
        };

        foreach (var (coleccion, indice) in indices)
        {
            try
            {
                await _db.GetCollection<BsonDocument>(coleccion).Indexes.CreateOneAsync(indice);
            }
            //también capturo el TimeoutException de cuando no hay conexión con MongoDB
            catch (Exception ex)
            {
                logger.LogWarning(ex, "No se pudo crear el índice {Indice} en {Coleccion}", indice.Options.Name, coleccion);
            }
        }
    }
}