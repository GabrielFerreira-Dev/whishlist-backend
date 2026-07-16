// Fake in-memory da porta IWishlistRepository — mesma ideia do FakeUserRepository em
// Knowletter.Auth.Tests: prova que a Application é testável sem Mongo real (DIP).
public class FakeWishlistRepository : IWishlistRepository
{
    private readonly Dictionary<Guid, Wishlist> _wishlists = new();

    public Task<Wishlist?> GetByIdAsync(WishlistId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_wishlists.GetValueOrDefault(id.Value));

    public Task<List<Wishlist>> GetByOwnerIdAsync(UserId ownerId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_wishlists.Values.Where(w => w.OwnerId == ownerId).ToList());

    public Task AddAsync(Wishlist wishlist, CancellationToken cancellationToken = default)
    {
        _wishlists[wishlist.Id.Value] = wishlist;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Wishlist wishlist, CancellationToken cancellationToken = default)
    {
        _wishlists[wishlist.Id.Value] = wishlist;
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(WishlistId id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_wishlists.Remove(id.Value));
}
