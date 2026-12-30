using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using Knowletter.Application.Identity;
using Knowletter.Domain.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Knowletter.Infrastructure.Identity;

public sealed class JwtOptions
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "knowletter";
    public string Audience { get; set; } = "knowletter-web";
    public int AccessTokenMinutes { get; set; } = 15;
}

public sealed class EmailOptions
{
    // Sem Host configurado, o link de recuperação vai para o log (uso em desenvolvimento).
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = "no-reply@localhost";
    public string WebUrl { get; set; } = "http://localhost:4200";
}

public sealed class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);
    public bool Verify(string password, string passwordHash) => BCrypt.Net.BCrypt.Verify(password, passwordHash);
}

public sealed class JwtAccessTokenIssuer(IOptions<JwtOptions> options) : IAccessTokenIssuer
{
    public (string Token, int ExpiresInSeconds) Issue(User user)
    {
        var jwt = options.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey));

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())],
            expires: DateTime.UtcNow.AddMinutes(jwt.AccessTokenMinutes),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), jwt.AccessTokenMinutes * 60);
    }
}

public sealed class PasswordResetNotifier(IOptions<EmailOptions> options, ILogger<PasswordResetNotifier> logger)
    : IPasswordResetNotifier
{
    public async Task SendAsync(string email, string name, string resetToken, CancellationToken ct = default)
    {
        var smtp = options.Value;
        var link = $"{smtp.WebUrl.TrimEnd('/')}/redefinir-senha?token={resetToken}";

        if (string.IsNullOrWhiteSpace(smtp.Host))
        {
            logger.LogWarning("SMTP não configurado. Link de recuperação: {Link}", link);
            return;
        }

        try
        {
            using var client = new SmtpClient(smtp.Host, smtp.Port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(smtp.User, smtp.Password),
            };
            using var message = new MailMessage(smtp.From, email, "Recuperação de senha",
                $"Olá, {name}.\n\nPara criar uma nova senha, acesse (válido por 1 hora):\n{link}\n");
            await client.SendMailAsync(message, ct);
        }
        catch (SmtpException ex)
        {
            // Não propaga: a resposta não pode revelar se a conta existe.
            logger.LogError(ex, "Falha ao enviar o e-mail de recuperação.");
        }
    }
}
