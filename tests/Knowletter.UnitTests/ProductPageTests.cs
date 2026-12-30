using System.Net;
using Knowletter.Infrastructure.Products;

namespace Knowletter.UnitTests;

public class ProductPageTests
{
    [Theory]
    [InlineData("1299.90", "1299.90")]
    [InlineData("R$ 1.299,90", "1299.90")]
    [InlineData("1,299.90", "1299.90")]
    [InlineData("1.299", "1299")]
    [InlineData("599,5", "599.50")]
    public void Parses_prices(string raw, string expected) =>
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), ProductPageParser.ParsePrice(raw));

    [Fact]
    public void Reads_json_ld_product()
    {
        const string html = """
            <html><head><script type="application/ld+json">
            {"@graph":[{"@type":"Product","name":"Micro-ondas 20L","brand":{"name":"Electrolux"},
              "image":["/foto.jpg"],"offers":[{"price":699.9}]}]}
            </script></head></html>
            """;

        var preview = ProductPageParser.Parse(html, new Uri("https://www.loja.com.br/p/1"));

        Assert.Equal("Micro-ondas 20L", preview.Title);
        Assert.Equal("Electrolux", preview.Brand);
        Assert.Equal("loja.com.br", preview.Store);
        Assert.Equal("https://www.loja.com.br/foto.jpg", preview.ImageUrl);
        Assert.Equal(699.9m, preview.Price);
    }

    [Fact]
    public void Falls_back_to_open_graph()
    {
        const string html = """
            <meta property="og:title" content="Geladeira"><meta property="og:site_name" content="Loja X">
            <meta property="product:price:amount" content="2.499,00">
            """;

        var preview = ProductPageParser.Parse(html, new Uri("https://x.com"));

        Assert.Equal("Geladeira", preview.Title);
        Assert.Equal("Loja X", preview.Store);
        Assert.Equal(2499m, preview.Price);
    }

    [Theory]
    [InlineData("127.0.0.1", false)]
    [InlineData("10.1.2.3", false)]
    [InlineData("192.168.0.10", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("::1", false)]
    [InlineData("fd00::1", false)]
    [InlineData("::ffff:127.0.0.1", false)]
    [InlineData("8.8.8.8", true)]
    public void Only_public_addresses_can_be_fetched(string ip, bool allowed) =>
        Assert.Equal(allowed, ProductPageReader.IsPublic(IPAddress.Parse(ip)));
}
