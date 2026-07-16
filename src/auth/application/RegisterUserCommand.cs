public sealed record RegisterUserCommand(string Name, string Email, string Password, string PasswordConfirmation)
    : ICommand<UserProfileResult>;

public sealed class RegisterUserCommandHandler : ICommandHandler<RegisterUserCommand, UserProfileResult>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public RegisterUserCommandHandler(IUserRepository userRepository, IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result<UserProfileResult>> HandleAsync(RegisterUserCommand command, CancellationToken cancellationToken = default)
    {
        if (command.Password.Length < 6)
            return Result.Failure<UserProfileResult>("Password must be at least 6 characters.");

        if (command.Password != command.PasswordConfirmation)
            return Result.Failure<UserProfileResult>("Password confirmation does not match.");

        EmailAddress email;
        try
        {
            email = EmailAddress.Create(command.Email);
        }
        catch (DomainException ex)
        {
            return Result.Failure<UserProfileResult>(ex.Message);
        }

        if (await _userRepository.GetByEmailAsync(email, cancellationToken) is not null)
            return Result.Failure<UserProfileResult>("Email is already registered.", ResultErrorType.Conflict);

        try
        {
            var passwordHash = _passwordHasher.Hash(command.Password);
            var user = User.Register(command.Name, email, passwordHash);

            await _userRepository.AddAsync(user, cancellationToken);

            return Result.Success(UserProfileResult.FromDomain(user));
        }
        catch (DomainException ex)
        {
            return Result.Failure<UserProfileResult>(ex.Message);
        }
    }
}
