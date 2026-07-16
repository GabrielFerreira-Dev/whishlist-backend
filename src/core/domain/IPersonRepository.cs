public interface IPersonRepository
{
    Task<Person?> GetByIdAsync(PersonId id, CancellationToken cancellationToken = default);
    Task<List<Person>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Person person, CancellationToken cancellationToken = default);
    Task UpdateAsync(Person person, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(PersonId id, CancellationToken cancellationToken = default);
}
