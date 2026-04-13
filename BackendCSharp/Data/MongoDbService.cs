using MongoDB.Driver;

namespace Backend_CSharp.Data;

public class MongoDbService
{
    private readonly IMongoDatabase _db;

    public MongoDbService(IConfiguration config)
    {
        // 1. Pillamos el enlace del appsettings.json
        var connectionString = config.GetConnectionString("MongoDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Falta configurar ConnectionStrings:MongoDb en appsettings o user-secrets.");
        }

        // 1.5 Leemos nombre de la base de datos desde configuración
        var databaseName = config["MongoDbSettings:DatabaseName"];
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            databaseName = "MiProyectoDB";
        }

        // 2. Creamos el cliente
        var client = new MongoClient(connectionString);

        // 3. Conectamos a la base de datos configurada
        _db = client.GetDatabase(databaseName);
    }

    // EL MÉTODO GENÉRICO: 
    // Este es el que usarás desde fuera para "agarrar" cualquier tabla.
    // Solo le pasas el modelo <T> y el nombre de la colección.
    public IMongoCollection<T> GetCollection<T>(string name)
    {
        return _db.GetCollection<T>(name);
    }
}