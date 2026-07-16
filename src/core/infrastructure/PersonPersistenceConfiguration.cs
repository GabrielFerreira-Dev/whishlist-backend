using MongoDB.Bson.Serialization;

// Mesmo motivo do WishlistPersistenceConfiguration: DomainEvents (herdado de AggregateRoot<TId>)
// não precisa de tratamento especial — AutoMap não inclui propriedades getter-only por padrão.
public static class PersonPersistenceConfiguration
{
    private static bool _configured;

    public static void Configure()
    {
        if (_configured) return;
        _configured = true;

        BsonClassMap.RegisterClassMap<Person>(cm =>
        {
            cm.AutoMap();
            cm.SetIgnoreExtraElements(true);
        });
    }
}
