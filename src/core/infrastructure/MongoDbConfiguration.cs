using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
}

public static class MongoDbServiceCollectionExtensions
{
    public static IServiceCollection AddCoreMongoPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
        BsonSerializer.RegisterSerializer(new WishlistIdSerializer());
        BsonSerializer.RegisterSerializer(new ItemIdSerializer());
        BsonSerializer.RegisterSerializer(new PersonIdSerializer());
        BsonSerializer.RegisterSerializer(new UserIdSerializer());
        BsonSerializer.RegisterSerializer(new EmailAddressSerializer());
        BsonSerializer.RegisterSerializer(new MoneySerializer());
        WishlistPersistenceConfiguration.Configure();
        PersonPersistenceConfiguration.Configure();

        var settings = configuration.GetSection("MongoDB").Get<MongoDbSettings>()
            ?? throw new InvalidOperationException("MongoDB configuration section is missing.");

        var client = new MongoClient(settings.ConnectionString);
        var database = client.GetDatabase(settings.DatabaseName);

        services.AddSingleton(database);
        services.AddScoped<IWishlistRepository, WishlistRepository>();
        services.AddScoped<IPersonRepository, PersonRepository>();

        return services;
    }
}
