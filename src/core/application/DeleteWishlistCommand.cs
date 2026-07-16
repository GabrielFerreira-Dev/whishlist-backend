public sealed record DeleteWishlistCommand(Guid WishlistId) : ICommand<Unit>;

public sealed class DeleteWishlistCommandHandler : ICommandHandler<DeleteWishlistCommand, Unit>
{
    private readonly IWishlistRepository _wishlistRepository;

    public DeleteWishlistCommandHandler(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<Result<Unit>> HandleAsync(DeleteWishlistCommand command, CancellationToken cancellationToken = default)
    {
        var deleted = await _wishlistRepository.DeleteAsync(WishlistId.From(command.WishlistId), cancellationToken);
        if (!deleted)
            return Result.Failure<Unit>("Wishlist not found.", ResultErrorType.NotFound);

        return Result.Success(Unit.Value);
    }
}
