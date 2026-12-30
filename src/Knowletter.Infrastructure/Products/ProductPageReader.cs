using System.Net;
using System.Net.Sockets;
using System.Text;
using Knowletter.Application.Products;
using Microsoft.Extensions.Logging;

namespace Knowletter.Infrastructure.Products;

public sealed class ProductPageReader(HttpClient http, ILogger<ProductPageReader> logger) : IProductPageReader
{
    private const int MaxBytes = 3 * 1024 * 1024;

    public async Task<ProductPreview?> ReadAsync(string url, CancellationToken ct = default)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") || !uri.IsDefaultPort)
            return null;

        try
        {
            using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "text/html")
                return null;

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            var buffer = new byte[MaxBytes];
            var length = await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, ct);

            var charset = response.Content.Headers.ContentType.CharSet?.Trim('"');
            var encoding = string.Equals(charset, "iso-8859-1", StringComparison.OrdinalIgnoreCase) ? Encoding.Latin1 : Encoding.UTF8;

            return ProductPageParser.Parse(encoding.GetString(buffer, 0, length), response.RequestMessage!.RequestUri!);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or SocketException or OperationCanceledException)
        {
            logger.LogInformation(ex, "Não foi possível ler a página do produto em {Host}.", uri.Host);
            return null;
        }
    }

    // A URL vem do usuário: sem isto o servidor poderia ser usado para acessar a rede interna (SSRF).
    // A checagem é feita no IP realmente conectado, então vale também para redirecionamentos.
    public static SocketsHttpHandler CreateSafeHandler() => new()
    {
        UseProxy = false,
        MaxAutomaticRedirections = 5,
        AutomaticDecompression = DecompressionMethods.All,
        ConnectCallback = async (context, ct) =>
        {
            var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
            if (addresses.Length == 0 || !addresses.All(IsPublic) || context.DnsEndPoint.Port is not (80 or 443))
                throw new HttpRequestException("Endereço não permitido.");

            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        },
    };

    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var v6 = address.GetAddressBytes();
            // Somente unicast global (2000::/3), sem 6to4 (2002::/16), que embute endereços IPv4.
            return (v6[0] & 0xE0) == 0x20 && !(v6[0] == 0x20 && v6[1] == 0x02);
        }

        var b = address.GetAddressBytes();
        return !(b[0] is 0 or 10 or 127 || b[0] >= 224
            || (b[0] == 100 && b[1] is >= 64 and <= 127)
            || (b[0] == 169 && b[1] == 254)
            || (b[0] == 172 && b[1] is >= 16 and <= 31)
            || (b[0] == 192 && b[1] == 168)
            || (b[0] == 192 && b[1] == 0)
            || (b[0] == 198 && b[1] is 18 or 19));
    }
}
