// Aggregate Root independente: continua sem nenhuma relação com Wishlist/User (é um contato
// simples, não uma conta de login) — mesma semântica que já existia antes da refatoração.
public sealed class Person : AggregateRoot<PersonId>
{
    public string Name { get; private set; } = string.Empty;
    public EmailAddress Email { get; private set; } = null!;
    public string? PhoneNumber { get; private set; }

    private Person()
    {
    }

    private Person(PersonId id, string name, EmailAddress email, string? phoneNumber) : base(id)
    {
        Name = name;
        Email = email;
        PhoneNumber = phoneNumber;
    }

    public static Person Create(string name, EmailAddress email, string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name cannot be empty.");

        return new Person(PersonId.New(), name.Trim(), email, phoneNumber);
    }

    public void UpdateDetails(string name, EmailAddress email, string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name cannot be empty.");

        Name = name.Trim();
        Email = email;
        PhoneNumber = phoneNumber;
    }
}
