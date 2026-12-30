using System.Globalization;
using System.Text.Json;
using AngleSharp.Html.Parser;
using Knowletter.Application.Products;

namespace Knowletter.Infrastructure.Products;

// Lê os metadados que as lojas publicam para buscadores: JSON-LD (schema.org/Product) e Open Graph.
public static class ProductPageParser
{
    public static ProductPreview Parse(string html, Uri pageUrl)
    {
        var document = new HtmlParser().ParseDocument(html);

        string? Meta(params string[] names) => names
            .Select(n => document.QuerySelector($"meta[property='{n}'], meta[name='{n}'], meta[itemprop='{n}']")?.GetAttribute("content"))
            .FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim();

        string? title = null, brand = null, image = null;
        decimal? price = null;

        foreach (var script in document.QuerySelectorAll("script[type='application/ld+json']"))
        {
            try
            {
                using var json = JsonDocument.Parse(script.TextContent);
                if (FindProduct(json.RootElement, 0) is not { } product)
                    continue;

                title = Text(product, "name");
                brand = Text(product, "brand");
                image = Text(product, "image");
                if (product.TryGetProperty("offers", out var offers))
                    price = ParsePrice(Text(offers, "price") ?? Text(offers, "lowPrice"));
                break;
            }
            catch (JsonException)
            {
                // Bloco inválido: tenta o próximo e, por fim, o Open Graph.
            }
        }

        title ??= Meta("og:title", "twitter:title") ?? document.Title?.Trim();
        image ??= Meta("og:image", "twitter:image");
        price ??= ParsePrice(Meta("product:price:amount", "og:price:amount", "price"));
        brand ??= Meta("product:brand", "og:brand");

        return new ProductPreview(
            Limit(title, 300),
            Limit(Meta("og:site_name") ?? pageUrl.Host.Replace("www.", ""), 80),
            Limit(brand, 80),
            Absolute(image, pageUrl),
            price);
    }

    public static decimal? ParsePrice(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var text = new string(raw.Where(ch => char.IsAsciiDigit(ch) || ch is '.' or ',').ToArray()).Trim('.', ',');
        var last = text.LastIndexOfAny(['.', ',']);
        if (last >= 0)
        {
            var separator = text[last];
            var mixed = text.Contains(separator == '.' ? ',' : '.');
            var repeated = text.IndexOf(separator) != last;
            // Um separador sozinho (ou repetido) seguido de 3 dígitos é de milhar: "1.299".
            var isDecimal = mixed || (!repeated && text.Length - last - 1 != 3);
            var integer = new string((isDecimal ? text[..last] : text).Where(char.IsAsciiDigit).ToArray());
            text = isDecimal ? $"{integer}.{text[(last + 1)..]}" : integer;
        }

        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) && value > 0
            ? Math.Round(value, 2)
            : null;
    }

    private static JsonElement? FindProduct(JsonElement element, int depth)
    {
        if (depth > 5)
            return null;

        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("@type", out var type) && type.ToString().Contains("Product"))
                return element.Clone();
            return element.TryGetProperty("@graph", out var graph) ? FindProduct(graph, depth + 1) : null;
        }

        if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray())
                if (FindProduct(item, depth + 1) is { } found)
                    return found;

        return null;
    }

    // Os campos do JSON-LD aparecem como texto, número, objeto ({name}/{url}) ou lista.
    private static string? Text(JsonElement element, string property)
    {
        if (element.ValueKind == JsonValueKind.Array)
            return element.GetArrayLength() == 0 ? null : Text(element[0], property);
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value))
            return null;

        return Scalar(value);
    }

    private static string? Scalar(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => value.GetString(),
        JsonValueKind.Number => value.GetRawText(),
        JsonValueKind.Array => value.GetArrayLength() == 0 ? null : Scalar(value[0]),
        JsonValueKind.Object => Text(value, "name") ?? Text(value, "url"),
        _ => null
    };

    private static string? Limit(string? value, int max) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length <= max ? value : value[..max];

    private static string? Absolute(string? url, Uri page) =>
        url is not null && Uri.TryCreate(page, url, out var absolute) && absolute.Scheme is "http" or "https"
        && absolute.AbsoluteUri.Length <= 2048
            ? absolute.AbsoluteUri
            : null;
}
