namespace Knowletter.Domain.Common;

public class DomainException(string message) : Exception(message);

public static class Guard
{
    public static string Required(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{field} é obrigatório.");

        return Optional(value, field, maxLength)!;
    }

    public static string? Optional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainException($"{field} deve ter no máximo {maxLength} caracteres.");

        return trimmed;
    }

    public static decimal Money(decimal value, string field)
    {
        if (value < 0 || value > 10_000_000m)
            throw new DomainException($"{field} está fora do intervalo permitido.");

        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    // Links vão parar em href/src no navegador: só http(s), nunca javascript: ou data:.
    public static string? HttpUrl(string? value, string field)
    {
        var url = Optional(value, field, 2048);
        if (url is null)
            return null;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new DomainException($"{field} deve ser um endereço http ou https.");

        return url;
    }
}
