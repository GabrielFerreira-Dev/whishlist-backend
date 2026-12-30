using System.Security.Cryptography;
using System.Text;
using Knowletter.Application.Common;
using Knowletter.Domain.Common;
using Knowletter.Domain.Identity;

namespace Knowletter.Application.Identity;

public sealed record UserProfile(Guid Id, string Name, string Email);

public sealed record Session(string AccessToken, string RefreshToken, int ExpiresIn, UserProfile User);

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher hasher,
    IAccessTokenIssuer tokens,
    IPasswordResetNotifier notifier,
    TimeProvider clock)
{
    private const int RefreshTokenDays = 7;
    private const string InvalidCredentials = "E-mail ou senha inválidos.";

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<Result<Session>> RegisterAsync(string name, string email, string password, CancellationToken ct = default)
    {
        try
        {
            ValidatePassword(password);
            var user = User.Register(name, email, hasher.Hash(password), Now);
            if (await users.GetByEmailAsync(user.Email, ct) is not null)
                return Result.Fail<Session>(new DuplicateEmailException().Message, ErrorType.Conflict);

            users.Add(user);
            var session = StartSession(user);
            await users.SaveChangesAsync(ct);
            return Result.Ok(session);
        }
        catch (DomainException ex) { return Result.Fail<Session>(ex.Message); }
        catch (DuplicateEmailException ex) { return Result.Fail<Session>(ex.Message, ErrorType.Conflict); }
    }

    public async Task<Result<Session>> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync((email ?? string.Empty).Trim().ToLowerInvariant(), ct);
        if (user is null || !hasher.Verify(password ?? string.Empty, user.PasswordHash))
            return Result.Fail<Session>(InvalidCredentials, ErrorType.Unauthorized);

        var session = StartSession(user);
        await users.SaveChangesAsync(ct);
        return Result.Ok(session);
    }

    public async Task<Result<Session>> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = HashToken(refreshToken);
        var user = await users.GetByRefreshTokenHashAsync(hash, ct);
        if (user is null || !user.HasActiveRefreshToken(hash, Now))
            return Result.Fail<Session>("Sessão expirada. Entre novamente.", ErrorType.Unauthorized);

        user.RevokeRefreshToken(hash);
        var session = StartSession(user);
        await users.SaveChangesAsync(ct);
        return Result.Ok(session);
    }

    public async Task<Result> LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = HashToken(refreshToken);
        var user = await users.GetByRefreshTokenHashAsync(hash, ct);
        if (user is not null)
        {
            user.RevokeRefreshToken(hash);
            await users.SaveChangesAsync(ct);
        }

        return Result.Ok();
    }

    // Responde igual exista ou não a conta, para não revelar quais e-mails estão cadastrados.
    public async Task<Result> RequestPasswordResetAsync(string email, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync((email ?? string.Empty).Trim().ToLowerInvariant(), ct);
        if (user is not null)
        {
            var token = NewToken();
            user.StartPasswordReset(HashToken(token), Now.AddHours(1));
            await users.SaveChangesAsync(ct);
            await notifier.SendAsync(user.Email, user.Name, token, ct);
        }

        return Result.Ok();
    }

    public async Task<Result> ResetPasswordAsync(string token, string newPassword, CancellationToken ct = default)
    {
        try
        {
            ValidatePassword(newPassword);
            var hash = HashToken(token);
            var user = await users.GetByResetTokenHashAsync(hash, ct)
                ?? throw new DomainException("Link de recuperação inválido ou expirado.");

            user.ResetPassword(hash, hasher.Hash(newPassword), Now);
            await users.SaveChangesAsync(ct);
            return Result.Ok();
        }
        catch (DomainException ex) { return Result.Fail(ex.Message); }
    }

    public async Task<Result<UserProfile>> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(userId, ct);
        return user is null
            ? Result.Fail<UserProfile>("Usuário não encontrado.", ErrorType.NotFound)
            : Result.Ok(new UserProfile(user.Id, user.Name, user.Email));
    }

    private Session StartSession(User user)
    {
        var (accessToken, expiresIn) = tokens.Issue(user);
        var refreshToken = NewToken();
        user.IssueRefreshToken(HashToken(refreshToken), Now.AddDays(RefreshTokenDays), Now);
        return new Session(accessToken, refreshToken, expiresIn, new UserProfile(user.Id, user.Name, user.Email));
    }

    private static void ValidatePassword(string? password)
    {
        // O BCrypt só considera os primeiros 72 bytes.
        if (password is null || password.Length < 8 || Encoding.UTF8.GetByteCount(password) > 72)
            throw new DomainException("A senha deve ter de 8 a 72 caracteres.");
    }

    private static string NewToken() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    private static string HashToken(string? token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token ?? string.Empty)));
}
