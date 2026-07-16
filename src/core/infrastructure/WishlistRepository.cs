using MongoDB.Driver;

public class WishlistRepository : IWishlistRepository
{
    private readonly IMongoCollection<Wishlist> _wishlists;

    public WishlistRepository(IMongoDatabase database)
    {
        _wishlists = database.GetCollection<Wishlist>("wishlists");
    }

    public async Task<Wishlist?> GetByIdAsync(WishlistId id, CancellationToken cancellationToken = default)
    {
        return await _wishlists.Find(w => w.Id == id).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<Wishlist>> GetByOwnerIdAsync(UserId ownerId, CancellationToken cancellationToken = default)
    {
        return await _wishlists.Find(w => w.OwnerId == ownerId).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Wishlist wishlist, CancellationToken cancellationToken = default)
    {
        await _wishlists.InsertOneAsync(wishlist, cancellationToken: cancellationToken);
    }

    public async Task UpdateAsync(Wishlist wishlist, CancellationToken cancellationToken = default)
    {
        var result = await _wishlists.ReplaceOneAsync(w => w.Id == wishlist.Id, wishlist, cancellationToken: cancellationToken);
        if (result.MatchedCount == 0)
            throw new DomainException($"Wishlist with id {wishlist.Id} not found.");
    }

    public async Task<bool> DeleteAsync(WishlistId id, CancellationToken cancellationToken = default)
    {
        var result = await _wishlists.DeleteOneAsync(w => w.Id == id, cancellationToken);
        return result.DeletedCount > 0;
    }
}
