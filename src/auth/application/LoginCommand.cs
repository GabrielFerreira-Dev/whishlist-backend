using Microsoft.Extensions.Options;

public sealed record LoginCommand(string Email, string Password) : ICommand<AuthenticationResult>;

public sealed class LoginCommandHandler : ICommandHandler<LoginCommand, AuthenticationResult>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly JwtSettings _jwtSettings;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IOptions<JwtSettings> jwtSettings)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _jwtSettings = jwtSettings.Value;
    }

    public async Task<Result<AuthenticationResult>> HandleAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        EmailAddress email;
        try
        {
            email = EmailAddress.Create(command.Email);
        }
        catch (DomainException)
        {
            return Result.Failure<AuthenticationResult>("Invalid email or password.", ResultErrorType.Unauthorized);
        }

        var user = await _userRepository.GetByEmailAsync(email, cancellationToken);
        if (user is null || !user.IsActive || !_passwordHasher.Verify(command.Password, user.PasswordHash))
            return Result.Failure<AuthenticationResult>("Invalid email or password.", ResultErrorType.Unauthorized);

        user.RecordLogin();
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshTokenValue();
        user.IssueRefreshToken(refreshToken, _jwtSettings.RefreshTokenExpirationDays);

        await _userRepository.UpdateAsync(user, cancellationToken);

        return Result.Success(new AuthenticationResult(
            accessToken,
            refreshToken,
            _jwtSettings.AccessTokenExpirationMinutes * 60,
            UserProfileResult.FromDomain(user)));
    }
}
