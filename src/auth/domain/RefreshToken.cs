// Entity filha do agregado User — nunca é acessada por um repositório próprio, só através de User.
public sealed class RefreshToken : Entity<Guid>
{
    public UserId UserId { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }

    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsActive => !IsRevoked && ExpiresAtUtc > DateTime.UtcNow;

    private RefreshToken()
    {
    }

    private RefreshToken(Guid id, UserId userId, string token, DateTime expiresAtUtc) : base(id)
    {
        UserId = userId;
        Token = token;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = DateTime.UtcNow;
    }

    internal static RefreshToken Issue(UserId userId, string token, int expirationDays)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new DomainException("Refresh token cannot be empty.");
        if (expirationDays <= 0)
            throw new DomainException("Refresh token expiration must be positive.");

        return new RefreshToken(Guid.NewGuid(), userId, token, DateTime.UtcNow.AddDays(expirationDays));
    }

    internal void Revoke() => RevokedAtUtc ??= DateTime.UtcNow;
}
