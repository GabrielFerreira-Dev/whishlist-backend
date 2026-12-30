namespace Knowletter.Application.Products;

// Dados sugeridos a partir da página; o usuário confere e edita antes de salvar.
public sealed record ProductPreview(string? Title, string? Store, string? Brand, string? ImageUrl, decimal? Price);

public interface IProductPageReader
{
    // null quando a página não pôde ser lida (loja bloqueou, endereço inválido...).
    Task<ProductPreview?> ReadAsync(string url, CancellationToken ct = default);
}
