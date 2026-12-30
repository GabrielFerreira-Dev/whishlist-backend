using Knowletter.Domain.Events;

namespace Knowletter.Application.Events;

// Sempre carrega o agregado completo (categorias, opções e contribuições).
public interface IEventRepository
{
    Task<GiftEvent?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<GiftEvent?> GetByShareTokenAsync(string shareToken, CancellationToken ct = default);
    Task<List<GiftEvent>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default);
    void Add(GiftEvent giftEvent);
    void Remove(GiftEvent giftEvent);
    Task SaveChangesAsync(CancellationToken ct = default);
}
