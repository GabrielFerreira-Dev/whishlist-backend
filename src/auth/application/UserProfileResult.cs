public sealed record UserProfileResult(
    Guid Id,
    string Name,
    string Email,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc)
{
    public static UserProfileResult FromDomain(User user) => new(
        user.Id.Value,
        user.Name,
        user.Email.Value,
        user.CreatedAtUtc,
        user.LastLoginAtUtc);
}

public sealed record AuthenticationResult(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds,
    UserProfileResult User);
