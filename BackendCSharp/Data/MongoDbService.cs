using MongoDB.Driver;

namespace Backend_CSharp.Data;

public class MongoDbService
{
    private readonly IMongoDatabase _db;

    public MongoDbService(IConfiguration config)
    {
        //cojo el connection string desde configuración para no dejarlo fijo en código
        var connectionString = config.GetConnectionString("MongoDb");
        //si viene vacio
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            //lanzo un error claro al arrancar para que el desarrollador sepa que falta configurar esto
            throw new InvalidOperationException("Falta configurar ConnectionStrings:MongoDb en appsettings o user-secrets.");
        }

        //leo desde la configuracion el nombre de la base de datos
        var databaseName = config["MongoDbSettings:DatabaseName"];
        //si viene vacio
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            //lanzo un warning controlado al arrancar para avisar que se usará el nombre por defecto
            databaseName = "MiProyectoDB";
        }

        //creo el cliente que se conecta a MongoDB
        var client = new MongoClient(connectionString);

        //conecto a la base de datos que se ha configurado o al nombre por defecto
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