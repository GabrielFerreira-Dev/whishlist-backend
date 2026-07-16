public sealed record AddItemCommand(Guid WishlistId, string Name, decimal Price, string? Currency, string? Url, string? ImageUrl)
    : ICommand<ItemResult>;

// Carrega o agregado inteiro, chama o método de domínio, salva o agregado inteiro de volta —
// nunca cria um Item "solto". Ver docs/architecture/03-ddd.md.
public sealed class AddItemCommandHandler : ICommandHandler<AddItemCommand, ItemResult>
{
    private readonly IWishlistRepository _wishlistRepository;

    public AddItemCommandHandler(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<Result<ItemResult>> HandleAsync(AddItemCommand command, CancellationToken cancellationToken = default)
    {
        var wishlist = await _wishlistRepository.GetByIdAsync(WishlistId.From(command.WishlistId), cancellationToken);
        if (wishlist is null)
            return Result.Failure<ItemResult>("Wishlist not found.", ResultErrorType.NotFound);

        try
        {
            var price = Money.Create(command.Price, command.Currency ?? "BRL");
            var item = wishlist.AddItem(command.Name, price, command.Url, command.ImageUrl);
            await _wishlistRepository.UpdateAsync(wishlist, cancellationToken);
            return Result.Success(ItemResult.FromDomain(wishlist, item));
        }
        catch (DomainException ex)
        {
            return Result.Failure<ItemResult>(ex.Message);
        }
    }
}
