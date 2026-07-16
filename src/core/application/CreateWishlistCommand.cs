public sealed record CreateWishlistCommand(Guid OwnerId, string Name, string? Description) : ICommand<WishlistResult>;

public sealed class CreateWishlistCommandHandler : ICommandHandler<CreateWishlistCommand, WishlistResult>
{
    private readonly IWishlistRepository _wishlistRepository;

    public CreateWishlistCommandHandler(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<Result<WishlistResult>> HandleAsync(CreateWishlistCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var wishlist = Wishlist.Create(UserId.From(command.OwnerId), command.Name, command.Description);
            await _wishlistRepository.AddAsync(wishlist, cancellationToken);
            return Result.Success(WishlistResult.FromDomain(wishlist));
        }
        catch (DomainException ex)
        {
            return Result.Failure<WishlistResult>(ex.Message);
        }
    }
}
