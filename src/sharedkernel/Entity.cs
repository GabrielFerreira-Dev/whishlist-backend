// Bloco técnico reutilizado pelos dois bounded contexts (Auth e Core) — não é modelo de domínio,
// é a mecânica comum de "o que é uma Entity" (identidade > estado). Ver docs/architecture/03-ddd.md.
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : notnull
{
    public TId Id { get; protected set; }

    protected Entity(TId id)
    {
        Id = id;
    }

    // Construtor sem parâmetros exigido pelo driver do MongoDB para reconstruir o objeto ao ler do banco;
    // o estado real só é considerado válido depois que os factories/aggregate roots aplicam as invariantes.
    protected Entity()
    {
        Id = default!;
    }

    public bool Equals(Entity<TId>? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (GetType() != other.GetType()) return false;
        return Id.Equals(other.Id);
    }

    public override bool Equals(object? obj) => Equals(obj as Entity<TId>);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) => Equals(left, right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !Equals(left, right);
}
