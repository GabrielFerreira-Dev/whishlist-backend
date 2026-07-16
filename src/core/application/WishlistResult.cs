public sealed record ItemResult(
    Guid Id,
    Guid WishlistId,
    string Name,
    string? Url,
    string? ImageUrl,
    decimal Price,
    string Currency,
    string Status)
{
    public static ItemResult FromDomain(Wishlist wishlist, Item item) => new(
        item.Id.Value,
        wishlist.Id.Value,
        item.Name,
        item.Url,
        item.ImageUrl,
        item.Price.Amount,
        item.Price.Currency,
        item.Status.ToString());
}

public sealed record WishlistResult(
    Guid Id,
    Guid OwnerId,
    string Name,
    string? Description,
    bool IsPublic,
    string? PublicShareToken,
    IReadOnlyList<ItemResult> Items)
{
    public static WishlistResult FromDomain(Wishlist wishlist) => new(
        wishlist.Id.Value,
        wishlist.OwnerId.Value,
        wishlist.Name,
        wishlist.Description,
        wishlist.IsPublic,
        wishlist.PublicShareToken,
        wishlist.Items.Select(i => ItemResult.FromDomain(wishlist, i)).ToList());
}
