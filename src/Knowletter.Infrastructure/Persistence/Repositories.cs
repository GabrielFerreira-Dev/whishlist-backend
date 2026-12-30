using Knowletter.Application.Events;
using Knowletter.Application.Identity;
using Knowletter.Domain.Events;
using Knowletter.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Knowletter.Infrastructure.Persistence;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    private IQueryable<User> Users => db.Users.Include(u => u.RefreshTokens);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<User?> GetByRefreshTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
        Users.FirstOrDefaultAsync(u => u.RefreshTokens.Any(t => t.TokenHash == tokenHash), ct);

    public Task<User?> GetByResetTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
        Users.FirstOrDefaultAsync(u => u.PasswordResetTokenHash == tokenHash, ct);

    public void Add(User user) => db.Users.Add(user);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

public sealed class EventRepository(AppDbContext db) : IEventRepository
{
    private IQueryable<GiftEvent> Events => db.Events
        .Include(e => e.Categories).ThenInclude(c => c.Options)
        .Include(e => e.Categories).ThenInclude(c => c.Contributions)
        .AsSplitQuery();

    public Task<GiftEvent?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Events.FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<GiftEvent?> GetByShareTokenAsync(string shareToken, CancellationToken ct = default) =>
        Events.FirstOrDefaultAsync(e => e.ShareToken == shareToken, ct);

    public Task<List<GiftEvent>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default) =>
        Events.Where(e => e.OwnerId == ownerId).ToListAsync(ct);

    public void Add(GiftEvent giftEvent) => db.Events.Add(giftEvent);

    public void Remove(GiftEvent giftEvent) => db.Events.Remove(giftEvent);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
