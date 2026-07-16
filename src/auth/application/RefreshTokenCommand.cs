using Microsoft.Extensions.Options;

public sealed record RefreshTokenCommand(string RefreshToken) : ICommand<AuthenticationResult>;

public sealed class RefreshTokenCommandHandler : ICommandHandler<RefreshTokenCommand, AuthenticationResult>
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenCommandHandler(IUserRepository userRepository, ITokenService tokenService, IOptions<JwtSettings> jwtSettings)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<Result<AuthenticationResult>> HandleAsync(RefreshTokenCommand command, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByRefreshTokenAsync(command.RefreshToken, cancellationToken);
        if (user is null || !user.IsRefreshTokenValid(command.RefreshToken))
            return Result.Failure<AuthenticationResult>("Invalid or expired refresh token.", ResultErrorType.Unauthorized);

        user.RevokeRefreshToken(command.RefreshToken);

        var accessToken = _tokenService.GenerateAccessToken(user);
        var newRefreshToken = _tokenService.GenerateRefreshTokenValue();
        user.IssueRefreshToken(newRefreshToken, _jwtSettings.RefreshTokenExpirationDays);

        await _userRepository.UpdateAsync(user, cancellationToken);

        return Result.Success(new AuthenticationResult(
            accessToken,
            newRefreshToken,
            _jwtSettings.AccessTokenExpirationMinutes * 60,
            UserProfileResult.FromDomain(user)));
    }
}
