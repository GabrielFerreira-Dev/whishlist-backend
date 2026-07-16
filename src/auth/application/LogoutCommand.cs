public sealed record LogoutCommand(string RefreshToken) : ICommand<Unit>;

public sealed class LogoutCommandHandler : ICommandHandler<LogoutCommand, Unit>
{
    private readonly IUserRepository _userRepository;

    public LogoutCommandHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<Unit>> HandleAsync(LogoutCommand command, CancellationToken cancellationToken = default)
    {
        // Idempotente de propósito: revogar um refresh token que não existe (mais) não é um erro
        // do ponto de vista de quem chama "logout" — o objetivo final (token inválido) já foi atingido.
        var user = await _userRepository.GetByRefreshTokenAsync(command.RefreshToken, cancellationToken);
        if (user is not null)
        {
            user.RevokeRefreshToken(command.RefreshToken);
            await _userRepository.UpdateAsync(user, cancellationToken);
        }

        return Result.Success(Unit.Value);
    }
}
