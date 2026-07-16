public sealed record PersonResult(Guid Id, string Name, string Email, string? PhoneNumber)
{
    public static PersonResult FromDomain(Person person) => new(
        person.Id.Value,
        person.Name,
        person.Email.Value,
        person.PhoneNumber);
}
