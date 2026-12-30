using Knowletter.Domain.Identity;

namespace Knowletter.Application.Identity;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<User?> GetByRefreshTokenHashAsync(string tokenHash, CancellationToken ct = default);
    Task<User?> GetByResetTokenHashAsync(string tokenHash, CancellationToken ct = default);
    void Add(User user);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface IAccessTokenIssuer
{
    (string Token, int ExpiresInSeconds) Issue(User user);
}

public interface IPasswordResetNotifier
{
    Task SendAsync(string email, string name, string resetToken, CancellationToken ct = default);
}
