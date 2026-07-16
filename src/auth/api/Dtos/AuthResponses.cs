public sealed class UserResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    public static UserResponse From(UserProfileResult result) => new()
    {
        Id = result.Id,
        Name = result.Name,
        Email = result.Email,
        CreatedAtUtc = result.CreatedAtUtc,
        LastLoginAtUtc = result.LastLoginAtUtc
    };
}

public sealed class TokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
    public UserResponse User { get; set; } = new();

    public static TokenResponse From(AuthenticationResult result) => new()
    {
        AccessToken = result.AccessToken,
        RefreshToken = result.RefreshToken,
        ExpiresIn = result.ExpiresInSeconds,
        User = UserResponse.From(result.User)
    };
}
