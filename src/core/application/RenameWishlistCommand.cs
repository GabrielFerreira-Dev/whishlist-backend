public sealed record RenameWishlistCommand(Guid WishlistId, string Name, string? Description) : ICommand<WishlistResult>;

public sealed class RenameWishlistCommandHandler : ICommandHandler<RenameWishlistCommand, WishlistResult>
{
    private readonly IWishlistRepository _wishlistRepository;

    public RenameWishlistCommandHandler(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<Result<WishlistResult>> HandleAsync(RenameWishlistCommand command, CancellationToken cancellationToken = default)
    {
        var wishlist = await _wishlistRepository.GetByIdAsync(WishlistId.From(command.WishlistId), cancellationToken);
        if (wishlist is null)
            return Result.Failure<WishlistResult>("Wishlist not found.", ResultErrorType.NotFound);

        try
        {
            wishlist.Rename(command.Name, command.Description);
        }
        catch (DomainException ex)
        {
            return Result.Failure<WishlistResult>(ex.Message);
        }

        await _wishlistRepository.UpdateAsync(wishlist, cancellationToken);
        return Result.Success(WishlistResult.FromDomain(wishlist));
    }
}
