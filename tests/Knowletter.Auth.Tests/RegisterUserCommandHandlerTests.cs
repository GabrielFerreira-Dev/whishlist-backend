using Xunit;

public class RegisterUserCommandHandlerTests
{
    private static RegisterUserCommandHandler CreateHandler(out FakeUserRepository repository)
    {
        repository = new FakeUserRepository();
        return new RegisterUserCommandHandler(repository, new FakePasswordHasher());
    }

    [Fact]
    public async Task HandleAsync_WithNewEmail_RegistersUser()
    {
        var handler = CreateHandler(out _);
        var command = new RegisterUserCommand("Ana", "ana@example.com", "senha123", "senha123");

        var result = await handler.HandleAsync(command);

        Assert.True(result.IsSuccess);
        Assert.Equal("Ana", result.Value.Name);
    }

    [Fact]
    public async Task HandleAsync_WithDuplicateEmail_ReturnsConflict()
    {
        var handler = CreateHandler(out var repository);
        await repository.AddAsync(User.Register("Existing", EmailAddress.Create("ana@example.com"), "hash"));

        var result = await handler.HandleAsync(new RegisterUserCommand("Ana", "ana@example.com", "senha123", "senha123"));

        Assert.True(result.IsFailure);
        Assert.Equal(ResultErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public async Task HandleAsync_WithMismatchedPasswordConfirmation_ReturnsValidationFailure()
    {
        var handler = CreateHandler(out _);

        var result = await handler.HandleAsync(new RegisterUserCommand("Ana", "ana@example.com", "senha123", "outrasenha"));

        Assert.True(result.IsFailure);
        Assert.Equal(ResultErrorType.Validation, result.ErrorType);
    }
}
