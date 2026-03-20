using MongoDB.Driver;

namespace Backend_CSharp.Data;

public class MongoDbService
{
    private readonly IMongoDatabase _db;

    public MongoDbService(IConfiguration config)
    {
        // 1. Pillamos el enlace del appsettings.json
        var connectionString = config.GetConnectionString("MongoDb");

        // 2. Creamos el cliente
        var client = new MongoClient(connectionString);

        // 3. Conectamos a la base de datos (Ponle el nombre que quieras)
        _db = client.GetDatabase("MiProyectoDB");
    }

    // EL MÉTODO GENÉRICO: 
    // Este es el que usarás desde fuera para "agarrar" cualquier tabla.
    // Solo le pasas el modelo <T> y el nombre de la colección.
    public IMongoCollection<T> GetCollection<T>(string name)
    {
        return _db.GetCollection<T>(name);
    }
}