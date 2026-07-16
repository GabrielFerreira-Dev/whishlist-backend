// Entity filha do agregado Wishlist. Construtor e métodos de mutação são "internal" DE PROPÓSITO:
// só código dentro deste assembly (ou seja, a própria Wishlist) pode criar/alterar um Item.
// Quem está fora (Application, Api) só consegue mexer em um Item através de métodos de Wishlist.
public sealed class Item : Entity<ItemId>
{
    public string Name { get; private set; } = string.Empty;
    public string? Url { get; private set; }
    public string? ImageUrl { get; private set; }
    public Money Price { get; private set; } = null!;
    public ItemStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    private Item()
    {
    }

    private Item(ItemId id, string name, Money price, string? url, string? imageUrl) : base(id)
    {
        Name = name;
        Price = price;
        Url = url;
        ImageUrl = imageUrl;
        Status = ItemStatus.Available;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    internal static Item Create(string name, Money price, string? url, string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Item name cannot be empty.");

        return new Item(ItemId.New(), name.Trim(), price, url, imageUrl);
    }

    internal void UpdateDetails(string name, Money price, string? url, string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Item name cannot be empty.");

        Name = name.Trim();
        Price = price;
        Url = url;
        ImageUrl = imageUrl;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    internal void MarkAsPurchased()
    {
        Status = ItemStatus.Purchased;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
