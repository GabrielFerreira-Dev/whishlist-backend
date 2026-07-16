using MongoDB.Driver;

public class PersonRepository : IPersonRepository
{
    private readonly IMongoCollection<Person> _persons;

    public PersonRepository(IMongoDatabase database)
    {
        _persons = database.GetCollection<Person>("persons");
    }

    public async Task<Person?> GetByIdAsync(PersonId id, CancellationToken cancellationToken = default)
    {
        return await _persons.Find(p => p.Id == id).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<Person>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _persons.Find(FilterDefinition<Person>.Empty).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Person person, CancellationToken cancellationToken = default)
    {
        await _persons.InsertOneAsync(person, cancellationToken: cancellationToken);
    }

    public async Task UpdateAsync(Person person, CancellationToken cancellationToken = default)
    {
        var result = await _persons.ReplaceOneAsync(p => p.Id == person.Id, person, cancellationToken: cancellationToken);
        if (result.MatchedCount == 0)
            throw new DomainException($"Person with id {person.Id} not found.");
    }

    public async Task<bool> DeleteAsync(PersonId id, CancellationToken cancellationToken = default)
    {
        var result = await _persons.DeleteOneAsync(p => p.Id == id, cancellationToken);
        return result.DeletedCount > 0;
    }
}
