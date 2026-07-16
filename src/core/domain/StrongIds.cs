// Ids fortes: impedem passar um ItemId onde se espera um WishlistId (e vice-versa) — o compilador
// pega esse tipo de erro em vez de estourar em runtime com um Guid errado.
public readonly record struct WishlistId(Guid Value)
{
    public static WishlistId New() => new(Guid.NewGuid());
    public static WishlistId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}

public readonly record struct ItemId(Guid Value)
{
    public static ItemId New() => new(Guid.NewGuid());
    public static ItemId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}

public readonly record struct PersonId(Guid Value)
{
    public static PersonId New() => new(Guid.NewGuid());
    public static PersonId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}

// Referência só por Id ao Aggregate Root User, que pertence ao bounded context de Auth — Core nunca
// carrega nem depende dos dados do User, só sabe "esse Guid identifica um dono em outro contexto".
public readonly record struct UserId(Guid Value)
{
    public static UserId New() => new(Guid.NewGuid());
    public static UserId From(Guid value) => new(value);
    public override string ToString() => Value.ToString();
}
