// Aggregate Root: única porta de entrada para criar/alterar/remover um Item. Isso corrige uma
// inconsistência real que existia antes da refatoração (Item tinha repositório e endpoints
// próprios, independentes da Wishlist) — ver docs/architecture/03-ddd.md.
public sealed class Wishlist : AggregateRoot<WishlistId>
{
    // Não é "readonly": o MongoDB.Driver precisa reatribuir esta lista via reflection ao
    // desserializar um documento existente — ver o comentário equivalente em Auth.Domain/User.cs.
    private List<Item> _items = new();

    public UserId OwnerId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public bool IsPublic { get; private set; }
    public string? PublicShareToken { get; private set; }
    public DateTime? ExpiresAtUtc { get; private set; }

    public IReadOnlyCollection<Item> Items => _items.AsReadOnly();

    private Wishlist()
    {
    }

    private Wishlist(WishlistId id, UserId ownerId, string name, string? description) : base(id)
    {
        OwnerId = ownerId;
        Name = name;
        Description = description;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
        IsPublic = false;
    }

    public static Wishlist Create(UserId ownerId, string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Wishlist name cannot be empty.");

        var wishlist = new Wishlist(WishlistId.New(), ownerId, name.Trim(), description);
        wishlist.AddDomainEvent(new WishlistCreatedDomainEvent(wishlist.Id, ownerId, DateTime.UtcNow));
        return wishlist;
    }

    public bool IsOwnedBy(UserId userId) => OwnerId == userId;

    public void Rename(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Wishlist name cannot be empty.");

        Name = name.Trim();
        Description = description;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public Item AddItem(string name, Money price, string? url, string? imageUrl)
    {
        var item = Item.Create(name, price, url, imageUrl);
        _items.Add(item);
        UpdatedAtUtc = DateTime.UtcNow;
        AddDomainEvent(new ItemAddedToWishlistDomainEvent(Id, item.Id, DateTime.UtcNow));
        return item;
    }

    public void UpdateItem(ItemId itemId, string name, Money price, string? url, string? imageUrl)
    {
        var item = GetItemOrThrow(itemId);
        item.UpdateDetails(name, price, url, imageUrl);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void RemoveItem(ItemId itemId)
    {
        var item = GetItemOrThrow(itemId);
        _items.Remove(item);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void MarkItemAsPurchased(ItemId itemId)
    {
        var item = GetItemOrThrow(itemId);
        item.MarkAsPurchased();
        UpdatedAtUtc = DateTime.UtcNow;
        AddDomainEvent(new ItemPurchasedDomainEvent(Id, itemId, DateTime.UtcNow));
    }

    public Item GetItemOrThrow(ItemId itemId)
    {
        return _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException($"Item {itemId} not found in wishlist {Id}.");
    }

    public void GeneratePublicShareLink(int expiresInDays = 30)
    {
        PublicShareToken = Guid.NewGuid().ToString("N");
        ExpiresAtUtc = DateTime.UtcNow.AddDays(expiresInDays);
        IsPublic = true;
    }

    public void RevokePublicShareLink()
    {
        PublicShareToken = null;
        ExpiresAtUtc = null;
        IsPublic = false;
    }
}
