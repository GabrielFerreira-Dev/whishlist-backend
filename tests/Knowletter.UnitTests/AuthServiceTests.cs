using Knowletter.Application.Common;
using Knowletter.Application.Identity;
using Knowletter.Domain.Identity;

namespace Knowletter.UnitTests;

public class AuthServiceTests
{
    private readonly FakeUsers _users = new();
    private readonly FakeNotifier _notifier = new();

    private AuthService Service() => new(_users, new FakeHasher(), new FakeIssuer(), _notifier, TimeProvider.System);

    [Fact]
    public async Task Refresh_token_is_single_use()
    {
        var service = Service();
        var session = (await service.RegisterAsync("Ana", "ana@example.com", "senha1234")).Value!;

        Assert.True((await service.RefreshAsync(session.RefreshToken)).IsSuccess);
        Assert.Equal(ErrorType.Unauthorized, (await service.RefreshAsync(session.RefreshToken)).ErrorType);
    }

    [Fact]
    public async Task Duplicate_email_is_rejected_regardless_of_case()
    {
        var service = Service();
        await service.RegisterAsync("Ana", "ana@example.com", "senha1234");

        var result = await service.RegisterAsync("Outra", " ANA@example.com ", "senha1234");

        Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task Password_reset_works_once_and_ends_sessions()
    {
        var service = Service();
        var session = (await service.RegisterAsync("Ana", "ana@example.com", "senha1234")).Value!;
        await service.RequestPasswordResetAsync("ana@example.com");
        var token = _notifier.LastToken!;

        Assert.True((await service.ResetPasswordAsync(token, "novaSenha123")).IsSuccess);
        Assert.False((await service.ResetPasswordAsync(token, "outraSenha123")).IsSuccess);
        Assert.False((await service.RefreshAsync(session.RefreshToken)).IsSuccess);
        Assert.True((await service.LoginAsync("ana@example.com", "novaSenha123")).IsSuccess);
    }

    private sealed class FakeUsers : IUserRepository
    {
        private readonly List<User> _items = [];

        public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) => Find(u => u.Id == id);
        public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) => Find(u => u.Email == email);
        public Task<User?> GetByRefreshTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
            Find(u => u.RefreshTokens.Any(t => t.TokenHash == tokenHash));
        public Task<User?> GetByResetTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
            Find(u => u.PasswordResetTokenHash == tokenHash);
        public void Add(User user) => _items.Add(user);
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;

        private Task<User?> Find(Func<User, bool> predicate) => Task.FromResult(_items.FirstOrDefault(predicate));
    }

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hash(string password) => "hash:" + password;
        public bool Verify(string password, string passwordHash) => passwordHash == Hash(password);
    }

    private sealed class FakeIssuer : IAccessTokenIssuer
    {
        public (string Token, int ExpiresInSeconds) Issue(User user) => ("access", 900);
    }

    private sealed class FakeNotifier : IPasswordResetNotifier
    {
        public string? LastToken { get; private set; }

        public Task SendAsync(string email, string name, string resetToken, CancellationToken ct = default)
        {
            LastToken = resetToken;
            return Task.CompletedTask;
        }
    }
}
