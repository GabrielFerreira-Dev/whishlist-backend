// Aggregate Root do bounded context de Auth. É a única porta de entrada para mudar seus
// RefreshTokens — nada fora daqui manipula um RefreshToken diretamente.
public sealed class User : AggregateRoot<UserId>
{
    // Não é "readonly": o MongoDB.Driver precisa reatribuir esta lista via reflection ao
    // desserializar um documento existente, e reflection não consegue popular um campo readonly
    // de instância nesse driver. É um detalhe de Infrastructure vazando uma restrição técnica —
    // documentado aqui porque é sutil e custou um bug real durante o desenvolvimento.
    private List<RefreshToken> _refreshTokens = new();

    public string Name { get; private set; } = string.Empty;
    public EmailAddress Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? LastLoginAtUtc { get; private set; }
    public bool IsActive { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    private User()
    {
    }

    private User(UserId id, string name, EmailAddress email, string passwordHash) : base(id)
    {
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
        CreatedAtUtc = DateTime.UtcNow;
        IsActive = true;
    }

    public static User Register(string name, EmailAddress email, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Name cannot be empty.");
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Password hash cannot be empty.");

        var user = new User(UserId.New(), name.Trim(), email, passwordHash);
        user.AddDomainEvent(new UserRegisteredDomainEvent(user.Id, DateTime.UtcNow));
        return user;
    }

    public void RecordLogin()
    {
        LastLoginAtUtc = DateTime.UtcNow;
        AddDomainEvent(new UserLoggedInDomainEvent(Id, DateTime.UtcNow));
    }

    public RefreshToken IssueRefreshToken(string token, int expirationDays)
    {
        var refreshToken = RefreshToken.Issue(Id, token, expirationDays);
        _refreshTokens.Add(refreshToken);
        return refreshToken;
    }

    public bool IsRefreshTokenValid(string token)
    {
        var refreshToken = _refreshTokens.FirstOrDefault(t => t.Token == token);
        return refreshToken is not null && refreshToken.IsActive;
    }

    public void RevokeRefreshToken(string token)
    {
        _refreshTokens.FirstOrDefault(t => t.Token == token)?.Revoke();
    }
}
