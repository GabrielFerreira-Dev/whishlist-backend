using Knowletter.Application.Common;
using Knowletter.Domain.Common;
using Knowletter.Domain.Events;

namespace Knowletter.Application.Events;

// Casos de uso de quem chega pelo link compartilhado, sem conta.
public sealed class PublicEventService(IEventRepository events, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<Result<PublicEventView>> GetAsync(string shareToken, CancellationToken ct = default)
    {
        var giftEvent = await events.GetByShareTokenAsync(shareToken, ct);
        return giftEvent is null
            ? Result.Fail<PublicEventView>("Lista não encontrada.", ErrorType.NotFound)
            : Result.Ok(PublicEventView.From(giftEvent));
    }

    public Task<Result<ContributionReceipt>> ContributeAsync(string shareToken, Guid categoryId, string name, string? message, decimal amount, CancellationToken ct = default) =>
        RegisterAsync(shareToken, categoryId, c => c.ContributeMoney(name, message, amount, Now), true, ct);

    public Task<Result<ContributionReceipt>> PurchaseAsync(string shareToken, Guid categoryId, Guid optionId, string name, string? message, CancellationToken ct = default) =>
        RegisterAsync(shareToken, categoryId, c => c.RegisterPurchase(optionId, name, message, Now), false, ct);

    private async Task<Result<ContributionReceipt>> RegisterAsync(string shareToken, Guid categoryId, Action<Category> register, bool revealPix, CancellationToken ct)
    {
        var giftEvent = await events.GetByShareTokenAsync(shareToken, ct);
        if (giftEvent is null)
            return Result.Fail<ContributionReceipt>("Lista não encontrada.", ErrorType.NotFound);

        try
        {
            register(giftEvent.GetCategory(categoryId));
            await events.SaveChangesAsync(ct);
            return Result.Ok(new ContributionReceipt(revealPix ? giftEvent.PixKey : null, PublicEventView.From(giftEvent)));
        }
        catch (DomainException ex) { return Result.Fail<ContributionReceipt>(ex.Message); }
        catch (ConcurrencyException ex) { return Result.Fail<ContributionReceipt>(ex.Message, ErrorType.Conflict); }
    }
}
