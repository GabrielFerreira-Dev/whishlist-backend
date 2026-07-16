public sealed record GetPersonQuery(Guid PersonId) : IQuery<PersonResult>;

public sealed class GetPersonQueryHandler : IQueryHandler<GetPersonQuery, PersonResult>
{
    private readonly IPersonRepository _personRepository;

    public GetPersonQueryHandler(IPersonRepository personRepository)
    {
        _personRepository = personRepository;
    }

    public async Task<Result<PersonResult>> HandleAsync(GetPersonQuery query, CancellationToken cancellationToken = default)
    {
        var person = await _personRepository.GetByIdAsync(PersonId.From(query.PersonId), cancellationToken);
        if (person is null)
            return Result.Failure<PersonResult>("Person not found.", ResultErrorType.NotFound);

        return Result.Success(PersonResult.FromDomain(person));
    }
}

public sealed record GetAllPersonsQuery : IQuery<List<PersonResult>>;

public sealed class GetAllPersonsQueryHandler : IQueryHandler<GetAllPersonsQuery, List<PersonResult>>
{
    private readonly IPersonRepository _personRepository;

    public GetAllPersonsQueryHandler(IPersonRepository personRepository)
    {
        _personRepository = personRepository;
    }

    public async Task<Result<List<PersonResult>>> HandleAsync(GetAllPersonsQuery query, CancellationToken cancellationToken = default)
    {
        var persons = await _personRepository.GetAllAsync(cancellationToken);
        return Result.Success(persons.Select(PersonResult.FromDomain).ToList());
    }
}
