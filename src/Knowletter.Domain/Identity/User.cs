using System.Text.RegularExpressions;
using Knowletter.Domain.Common;

namespace Knowletter.Domain.Identity;

// Os tokens (refresh e de recuperação de senha) chegam aqui já como hash: o valor em claro
// nunca é persistido.
public sealed partial class User
{
    private readonly List<RefreshToken> _refreshTokens = [];

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string? PasswordResetTokenHash { get; private set; }
    public DateTime? PasswordResetExpiresAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens;

    private User() { }

    public static User Register(string name, string email, string passwordHash, DateTime nowUtc) => new()
    {
        Id = Guid.NewGuid(),
        Name = Guard.Required(name, "Nome", 120),
        Email = NormalizeEmail(email),
        PasswordHash = passwordHash,
        CreatedAtUtc = nowUtc,
    };

    public static string NormalizeEmail(string? email)
    {
        var normalized = Guard.Required(email, "E-mail", 254).ToLowerInvariant();
        if (!EmailPattern().IsMatch(normalized))
            throw new DomainException("E-mail inválido.");

        return normalized;
    }

    public void IssueRefreshToken(string tokenHash, DateTime expiresAtUtc, DateTime nowUtc)
    {
        _refreshTokens.RemoveAll(t => t.ExpiresAtUtc <= nowUtc);
        _refreshTokens.Add(new RefreshToken(tokenHash, expiresAtUtc));
    }

    public bool HasActiveRefreshToken(string tokenHash, DateTime nowUtc) =>
        _refreshTokens.Any(t => t.TokenHash == tokenHash && t.ExpiresAtUtc > nowUtc);

    public void RevokeRefreshToken(string tokenHash) =>
        _refreshTokens.RemoveAll(t => t.TokenHash == tokenHash);

    public void StartPasswordReset(string tokenHash, DateTime expiresAtUtc)
    {
        PasswordResetTokenHash = tokenHash;
        PasswordResetExpiresAtUtc = expiresAtUtc;
    }

    public void ResetPassword(string tokenHash, string newPasswordHash, DateTime nowUtc)
    {
        if (PasswordResetTokenHash != tokenHash || PasswordResetExpiresAtUtc <= nowUtc)
            throw new DomainException("Link de recuperação inválido ou expirado.");

        PasswordHash = newPasswordHash;
        PasswordResetTokenHash = null;
        PasswordResetExpiresAtUtc = null;
        _refreshTokens.Clear();
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}

public sealed class RefreshToken
{
    public Guid Id { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; private set; }

    private RefreshToken() { }

    internal RefreshToken(string tokenHash, DateTime expiresAtUtc)
    {
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
    }
}
