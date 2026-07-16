// Fake in-memory da porta IUserRepository — sem Mongo, sem mocks. Só é possível porque a
// Application depende da interface (Domain), não da implementação concreta (Infrastructure).
// Ver docs/architecture/02-solid.md (DIP) e 01-clean-architecture.md.
public class FakeUserRepository : IUserRepository
{
    private readonly Dictionary<Guid, User> _users = new();

    public Task<User?> GetByIdAsync(UserId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.GetValueOrDefault(id.Value));

    public Task<User?> GetByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.Values.FirstOrDefault(u => u.Email == email));

    public Task<User?> GetByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken = default) =>
        Task.FromResult(_users.Values.FirstOrDefault(u => u.IsRefreshTokenValid(refreshToken)));

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        _users[user.Id.Value] = user;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        _users[user.Id.Value] = user;
        return Task.CompletedTask;
    }
}

public class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hashed:{password}";

    public bool Verify(string password, string passwordHash) => passwordHash == $"hashed:{password}";
}
