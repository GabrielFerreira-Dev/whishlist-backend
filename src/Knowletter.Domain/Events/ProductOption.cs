using Knowletter.Domain.Common;

namespace Knowletter.Domain.Events;

public sealed record ProductDetails(
    string Title,
    string? Url,
    string? Store,
    string? Brand,
    string? ImageUrl,
    decimal Price,
    decimal Shipping);

public sealed class ProductOption
{
    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Url { get; private set; }
    public string? Store { get; private set; }
    public string? Brand { get; private set; }
    public string? ImageUrl { get; private set; }
    public decimal Price { get; private set; }
    public decimal Shipping { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public decimal TotalPrice => Price + Shipping;

    private ProductOption() { }

    internal ProductOption(ProductDetails details, DateTime nowUtc)
    {
        Id = Guid.NewGuid();
        CreatedAtUtc = nowUtc;
        Update(details);
    }

    internal void Update(ProductDetails details)
    {
        var price = Guard.Money(details.Price, "Preço");
        if (price <= 0)
            throw new DomainException("O preço deve ser maior que zero.");

        Title = Guard.Required(details.Title, "Título", 300);
        Url = Guard.HttpUrl(details.Url, "Link do produto");
        Store = Guard.Optional(details.Store, "Loja", 80);
        Brand = Guard.Optional(details.Brand, "Marca", 80);
        ImageUrl = Guard.HttpUrl(details.ImageUrl, "Imagem");
        Price = price;
        Shipping = Guard.Money(details.Shipping, "Frete");
    }
}
