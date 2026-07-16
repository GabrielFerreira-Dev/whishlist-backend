public sealed record UpdateItemCommand(Guid WishlistId, Guid ItemId, string Name, decimal Price, string? Currency, string? Url, string? ImageUrl)
    : ICommand<ItemResult>;

public sealed class UpdateItemCommandHandler : ICommandHandler<UpdateItemCommand, ItemResult>
{
    private readonly IWishlistRepository _wishlistRepository;

    public UpdateItemCommandHandler(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<Result<ItemResult>> HandleAsync(UpdateItemCommand command, CancellationToken cancellationToken = default)
    {
        var wishlist = await _wishlistRepository.GetByIdAsync(WishlistId.From(command.WishlistId), cancellationToken);
        if (wishlist is null)
            return Result.Failure<ItemResult>("Wishlist not found.", ResultErrorType.NotFound);

        var itemId = ItemId.From(command.ItemId);
        if (wishlist.Items.All(i => i.Id != itemId))
            return Result.Failure<ItemResult>($"Item {itemId} not found in wishlist {wishlist.Id}.", ResultErrorType.NotFound);

        try
        {
            var price = Money.Create(command.Price, command.Currency ?? "BRL");
            wishlist.UpdateItem(itemId, command.Name, price, command.Url, command.ImageUrl);
            await _wishlistRepository.UpdateAsync(wishlist, cancellationToken);
            return Result.Success(ItemResult.FromDomain(wishlist, wishlist.GetItemOrThrow(itemId)));
        }
        catch (DomainException ex)
        {
            return Result.Failure<ItemResult>(ex.Message);
        }
    }
}
