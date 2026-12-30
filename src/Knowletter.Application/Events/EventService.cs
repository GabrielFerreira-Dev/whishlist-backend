using Knowletter.Application.Common;
using Knowletter.Domain.Common;
using Knowletter.Domain.Events;

namespace Knowletter.Application.Events;

public sealed record EventInput(string Name, string? Description, DateOnly? Date, string? PixKey);

// Casos de uso do organizador. Todo acesso passa por LoadAsync, que confere o dono.
public sealed class EventService(IEventRepository events, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<Result<List<EventSummary>>> ListAsync(Guid userId, CancellationToken ct = default)
    {
        var list = await events.ListByOwnerAsync(userId, ct);
        return Result.Ok(list.OrderByDescending(e => e.CreatedAtUtc)
            .Select(e => new EventSummary(e.Id, e.Name, e.Date, e.ProgressPercent, e.Categories.Count))
            .ToList());
    }

    public async Task<Result<OwnerEventView>> GetAsync(Guid userId, Guid eventId, CancellationToken ct = default)
    {
        var giftEvent = await LoadAsync(userId, eventId, ct);
        return giftEvent is null ? NotFound() : Result.Ok(OwnerEventView.From(giftEvent));
    }

    public async Task<Result<OwnerEventView>> CreateAsync(Guid userId, EventInput input, CancellationToken ct = default)
    {
        try
        {
            var giftEvent = GiftEvent.Create(userId, input.Name, input.Description, input.Date, input.PixKey, Now);
            events.Add(giftEvent);
            await events.SaveChangesAsync(ct);
            return Result.Ok(OwnerEventView.From(giftEvent));
        }
        catch (DomainException ex) { return Result.Fail<OwnerEventView>(ex.Message); }
    }

    public async Task<Result> DeleteAsync(Guid userId, Guid eventId, CancellationToken ct = default)
    {
        var giftEvent = await LoadAsync(userId, eventId, ct);
        if (giftEvent is null)
            return NotFound();

        events.Remove(giftEvent);
        await events.SaveChangesAsync(ct);
        return Result.Ok();
    }

    public Task<Result<OwnerEventView>> UpdateAsync(Guid userId, Guid eventId, EventInput input, CancellationToken ct = default) =>
        ChangeAsync(userId, eventId, e => e.Update(input.Name, input.Description, input.Date, input.PixKey), ct);

    public Task<Result<OwnerEventView>> AddCategoryAsync(Guid userId, Guid eventId, string name, CancellationToken ct = default) =>
        ChangeAsync(userId, eventId, e => e.AddCategory(name, Now), ct);

    public Task<Result<OwnerEventView>> RenameCategoryAsync(Guid userId, Guid eventId, Guid categoryId, string name, CancellationToken ct = default) =>
        ChangeAsync(userId, eventId, e => e.GetCategory(categoryId).Rename(name), ct);

    public Task<Result<OwnerEventView>> RemoveCategoryAsync(Guid userId, Guid eventId, Guid categoryId, CancellationToken ct = default) =>
        ChangeAsync(userId, eventId, e => e.RemoveCategory(categoryId), ct);

    public Task<Result<OwnerEventView>> AddOptionAsync(Guid userId, Guid eventId, Guid categoryId, ProductDetails details, CancellationToken ct = default) =>
        ChangeAsync(userId, eventId, e => e.GetCategory(categoryId).AddOption(details, Now), ct);

    public Task<Result<OwnerEventView>> UpdateOptionAsync(Guid userId, Guid eventId, Guid categoryId, Guid optionId, ProductDetails details, CancellationToken ct = default) =>
        ChangeAsync(userId, eventId, e => e.GetCategory(categoryId).UpdateOption(optionId, details), ct);

    public Task<Result<OwnerEventView>> RemoveOptionAsync(Guid userId, Guid eventId, Guid categoryId, Guid optionId, CancellationToken ct = default) =>
        ChangeAsync(userId, eventId, e => e.GetCategory(categoryId).RemoveOption(optionId), ct);

    public Task<Result<OwnerEventView>> ConfirmContributionAsync(Guid userId, Guid eventId, Guid categoryId, Guid contributionId, CancellationToken ct = default) =>
        ChangeAsync(userId, eventId, e => e.GetCategory(categoryId).ConfirmContribution(contributionId), ct);

    public Task<Result<OwnerEventView>> CancelContributionAsync(Guid userId, Guid eventId, Guid categoryId, Guid contributionId, CancellationToken ct = default) =>
        ChangeAsync(userId, eventId, e => e.GetCategory(categoryId).CancelContribution(contributionId), ct);

    private async Task<Result<OwnerEventView>> ChangeAsync(Guid userId, Guid eventId, Action<GiftEvent> change, CancellationToken ct)
    {
        var giftEvent = await LoadAsync(userId, eventId, ct);
        if (giftEvent is null)
            return NotFound();

        try
        {
            change(giftEvent);
            await events.SaveChangesAsync(ct);
            return Result.Ok(OwnerEventView.From(giftEvent));
        }
        catch (DomainException ex) { return Result.Fail<OwnerEventView>(ex.Message); }
        catch (ConcurrencyException ex) { return Result.Fail<OwnerEventView>(ex.Message, ErrorType.Conflict); }
    }

    // Evento de outra pessoa responde como inexistente.
    private async Task<GiftEvent?> LoadAsync(Guid userId, Guid eventId, CancellationToken ct)
    {
        var giftEvent = await events.GetByIdAsync(eventId, ct);
        return giftEvent?.OwnerId == userId ? giftEvent : null;
    }

    private static Result<OwnerEventView> NotFound() => Result.Fail<OwnerEventView>("Evento não encontrado.", ErrorType.NotFound);
}
