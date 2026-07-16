public sealed class CreateWishlistRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class UpdateWishlistRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class WishlistResponse
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsPublic { get; set; }
    public List<ItemResponse> Items { get; set; } = new();

    public static WishlistResponse From(WishlistResult result) => new()
    {
        Id = result.Id,
        OwnerId = result.OwnerId,
        Name = result.Name,
        Description = result.Description,
        IsPublic = result.IsPublic,
        Items = result.Items.Select(ItemResponse.From).ToList()
    };
}
