public sealed record RemoveItemCommand(Guid WishlistId, Guid ItemId) : ICommand<Unit>;

public sealed class RemoveItemCommandHandler : ICommandHandler<RemoveItemCommand, Unit>
{
    private readonly IWishlistRepository _wishlistRepository;

    public RemoveItemCommandHandler(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<Result<Unit>> HandleAsync(RemoveItemCommand command, CancellationToken cancellationToken = default)
    {
        var wishlist = await _wishlistRepository.GetByIdAsync(WishlistId.From(command.WishlistId), cancellationToken);
        if (wishlist is null)
            return Result.Failure<Unit>("Wishlist not found.", ResultErrorType.NotFound);

        try
        {
            wishlist.RemoveItem(ItemId.From(command.ItemId));
        }
        catch (DomainException ex)
        {
            return Result.Failure<Unit>(ex.Message, ResultErrorType.NotFound);
        }

        await _wishlistRepository.UpdateAsync(wishlist, cancellationToken);
        return Result.Success(Unit.Value);
    }
}
