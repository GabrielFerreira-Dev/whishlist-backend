// Sem IItemRepository: um Item só existe dentro do documento da sua Wishlist. Ver
// docs/architecture/03-ddd.md ("por que Item não tem repositório próprio").
public interface IWishlistRepository
{
    Task<Wishlist?> GetByIdAsync(WishlistId id, CancellationToken cancellationToken = default);
    Task<List<Wishlist>> GetByOwnerIdAsync(UserId ownerId, CancellationToken cancellationToken = default);
    Task AddAsync(Wishlist wishlist, CancellationToken cancellationToken = default);
    Task UpdateAsync(Wishlist wishlist, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(WishlistId id, CancellationToken cancellationToken = default);
}
