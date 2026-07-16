using MongoDB.Bson.Serialization;

// Mapeamento explícito: Wishlist e Item não têm nenhum atributo de MongoDB. O item mora embutido
// no mesmo documento da wishlist ("items"), refletindo a regra de agregado — não existe mais uma
// coleção "items" separada como antes da refatoração.
//
// `DomainEvents` (herdado de AggregateRoot<TId>) não precisa de tratamento especial — ver o
// comentário equivalente em UserPersistenceConfiguration para o motivo (AutoMap não inclui
// propriedades getter-only por padrão).
public static class WishlistPersistenceConfiguration
{
    private static bool _configured;

    public static void Configure()
    {
        if (_configured) return;
        _configured = true;

        BsonClassMap.RegisterClassMap<Wishlist>(cm =>
        {
            cm.AutoMap();
            cm.MapField("_items").SetElementName("items");
            cm.SetIgnoreExtraElements(true);
        });

        // Item é uma Entity "comum" (não AggregateRoot), então não tem DomainEvents —
        // AutoMap funciona sem ressalvas.
        BsonClassMap.RegisterClassMap<Item>(cm =>
        {
            cm.AutoMap();
            cm.SetIgnoreExtraElements(true);
        });
    }
}
