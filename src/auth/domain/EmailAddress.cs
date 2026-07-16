using System.Text.RegularExpressions;

// Value Object duplicado de propósito em Core.Domain: bounded contexts diferentes não devem
// compartilhar modelo de domínio, só conceitos técnicos (ver docs/architecture/03-ddd.md).
public sealed class EmailAddress : ValueObject
{
    private static readonly Regex Pattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public string Value { get; }

    private EmailAddress(string value)
    {
        Value = value;
    }

    public static EmailAddress Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Email address cannot be empty.");

        var normalized = value.Trim().ToLowerInvariant();
        if (!Pattern.IsMatch(normalized))
            throw new DomainException($"'{value}' is not a valid email address.");

        return new EmailAddress(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
