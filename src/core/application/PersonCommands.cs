public sealed record CreatePersonCommand(string Name, string Email, string? PhoneNumber) : ICommand<PersonResult>;

public sealed class CreatePersonCommandHandler : ICommandHandler<CreatePersonCommand, PersonResult>
{
    private readonly IPersonRepository _personRepository;

    public CreatePersonCommandHandler(IPersonRepository personRepository)
    {
        _personRepository = personRepository;
    }

    public async Task<Result<PersonResult>> HandleAsync(CreatePersonCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var person = Person.Create(command.Name, EmailAddress.Create(command.Email), command.PhoneNumber);
            await _personRepository.AddAsync(person, cancellationToken);
            return Result.Success(PersonResult.FromDomain(person));
        }
        catch (DomainException ex)
        {
            return Result.Failure<PersonResult>(ex.Message);
        }
    }
}

public sealed record UpdatePersonCommand(Guid PersonId, string Name, string Email, string? PhoneNumber) : ICommand<PersonResult>;

public sealed class UpdatePersonCommandHandler : ICommandHandler<UpdatePersonCommand, PersonResult>
{
    private readonly IPersonRepository _personRepository;

    public UpdatePersonCommandHandler(IPersonRepository personRepository)
    {
        _personRepository = personRepository;
    }

    public async Task<Result<PersonResult>> HandleAsync(UpdatePersonCommand command, CancellationToken cancellationToken = default)
    {
        var person = await _personRepository.GetByIdAsync(PersonId.From(command.PersonId), cancellationToken);
        if (person is null)
            return Result.Failure<PersonResult>("Person not found.", ResultErrorType.NotFound);

        try
        {
            person.UpdateDetails(command.Name, EmailAddress.Create(command.Email), command.PhoneNumber);
        }
        catch (DomainException ex)
        {
            return Result.Failure<PersonResult>(ex.Message);
        }

        await _personRepository.UpdateAsync(person, cancellationToken);
        return Result.Success(PersonResult.FromDomain(person));
    }
}

public sealed record DeletePersonCommand(Guid PersonId) : ICommand<Unit>;

public sealed class DeletePersonCommandHandler : ICommandHandler<DeletePersonCommand, Unit>
{
    private readonly IPersonRepository _personRepository;

    public DeletePersonCommandHandler(IPersonRepository personRepository)
    {
        _personRepository = personRepository;
    }

    public async Task<Result<Unit>> HandleAsync(DeletePersonCommand command, CancellationToken cancellationToken = default)
    {
        var deleted = await _personRepository.DeleteAsync(PersonId.From(command.PersonId), cancellationToken);
        if (!deleted)
            return Result.Failure<Unit>("Person not found.", ResultErrorType.NotFound);

        return Result.Success(Unit.Value);
    }
}
