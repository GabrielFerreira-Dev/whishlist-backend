using MongoDB.Bson.Serialization;

// Mapeamento explícito de persistência: o Domain (User, RefreshToken) não tem um único atributo
// de MongoDB — quem sabe como guardar isso em um documento é só a Infrastructure.
//
// `DomainEvents` (herdado de AggregateRoot<TId>) é um getter-only computado a partir de um campo
// privado — o AutoMap do driver não inclui esse tipo de propriedade por padrão (só considera
// membros com getter+setter), então não precisa de nenhum tratamento especial aqui. `Id`
// (também herdado) É incluído normalmente pelo AutoMap.
public static class UserPersistenceConfiguration
{
    private static bool _configured;

    public static void Configure()
    {
        if (_configured) return;
        _configured = true;

        BsonClassMap.RegisterClassMap<User>(cm =>
        {
            cm.AutoMap();
            cm.MapField("_refreshTokens").SetElementName("refreshTokens");
            cm.SetIgnoreExtraElements(true);
        });

        // RefreshToken é uma Entity "comum" (não AggregateRoot), então não tem DomainEvents —
        // AutoMap funciona sem ressalvas.
        BsonClassMap.RegisterClassMap<RefreshToken>(cm =>
        {
            cm.AutoMap();
            cm.SetIgnoreExtraElements(true);
        });
    }
}
