public sealed class CreateItemRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? ImageUrl { get; set; }
    public decimal Price { get; set; }
    public string? Currency { get; set; }
}

public sealed class UpdateItemRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? ImageUrl { get; set; }
    public decimal Price { get; set; }
    public string? Currency { get; set; }
}

public sealed class ItemResponse
{
    public Guid Id { get; set; }
    public Guid WishlistId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? ImageUrl { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public static ItemResponse From(ItemResult result) => new()
    {
        Id = result.Id,
        WishlistId = result.WishlistId,
        Name = result.Name,
        Url = result.Url,
        ImageUrl = result.ImageUrl,
        Price = result.Price,
        Currency = result.Currency,
        Status = result.Status
    };
}
