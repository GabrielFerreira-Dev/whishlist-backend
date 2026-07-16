public sealed class CreatePersonRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
}

public sealed class UpdatePersonRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
}

public sealed class PersonResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }

    public static PersonResponse From(PersonResult result) => new()
    {
        Id = result.Id,
        Name = result.Name,
        Email = result.Email,
        PhoneNumber = result.PhoneNumber
    };
}
