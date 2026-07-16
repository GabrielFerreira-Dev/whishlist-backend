public sealed record GetWishlistQuery(Guid WishlistId) : IQuery<WishlistResult>;

public sealed class GetWishlistQueryHandler : IQueryHandler<GetWishlistQuery, WishlistResult>
{
    private readonly IWishlistRepository _wishlistRepository;

    public GetWishlistQueryHandler(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<Result<WishlistResult>> HandleAsync(GetWishlistQuery query, CancellationToken cancellationToken = default)
    {
        var wishlist = await _wishlistRepository.GetByIdAsync(WishlistId.From(query.WishlistId), cancellationToken);
        if (wishlist is null)
            return Result.Failure<WishlistResult>("Wishlist not found.", ResultErrorType.NotFound);

        return Result.Success(WishlistResult.FromDomain(wishlist));
    }
}

public sealed record GetOwnerWishlistsQuery(Guid OwnerId) : IQuery<List<WishlistResult>>;

public sealed class GetOwnerWishlistsQueryHandler : IQueryHandler<GetOwnerWishlistsQuery, List<WishlistResult>>
{
    private readonly IWishlistRepository _wishlistRepository;

    public GetOwnerWishlistsQueryHandler(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<Result<List<WishlistResult>>> HandleAsync(GetOwnerWishlistsQuery query, CancellationToken cancellationToken = default)
    {
        var wishlists = await _wishlistRepository.GetByOwnerIdAsync(UserId.From(query.OwnerId), cancellationToken);
        return Result.Success(wishlists.Select(WishlistResult.FromDomain).ToList());
    }
}

public sealed record GetItemQuery(Guid WishlistId, Guid ItemId) : IQuery<ItemResult>;

public sealed class GetItemQueryHandler : IQueryHandler<GetItemQuery, ItemResult>
{
    private readonly IWishlistRepository _wishlistRepository;

    public GetItemQueryHandler(IWishlistRepository wishlistRepository)
    {
        _wishlistRepository = wishlistRepository;
    }

    public async Task<Result<ItemResult>> HandleAsync(GetItemQuery query, CancellationToken cancellationToken = default)
    {
        var wishlist = await _wishlistRepository.GetByIdAsync(WishlistId.From(query.WishlistId), cancellationToken);
        if (wishlist is null)
            return Result.Failure<ItemResult>("Wishlist not found.", ResultErrorType.NotFound);

        var item = wishlist.Items.FirstOrDefault(i => i.Id == ItemId.From(query.ItemId));
        if (item is null)
            return Result.Failure<ItemResult>("Item not found.", ResultErrorType.NotFound);

        return Result.Success(ItemResult.FromDomain(wishlist, item));
    }
}
