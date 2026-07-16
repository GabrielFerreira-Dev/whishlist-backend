// Id forte: impede passar um Guid qualquer (ou o Id de outra entidade) onde se espera um UserId.
public readonly record struct UserId(Guid Value)
{
    public static UserId New() => new(Guid.NewGuid());

    public static UserId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
