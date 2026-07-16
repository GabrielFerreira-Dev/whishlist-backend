using Xunit;

public class UserTests
{
    private static EmailAddress Email() => EmailAddress.Create("ana@example.com");

    [Fact]
    public void Register_WithValidData_CreatesUserAndRaisesDomainEvent()
    {
        var user = User.Register("Ana", Email(), "hashed-password");

        Assert.Equal("Ana", user.Name);
        Assert.True(user.IsActive);
        Assert.Contains(user.DomainEvents, e => e is UserRegisteredDomainEvent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_WithoutName_Throws(string name)
    {
        Assert.Throws<DomainException>(() => User.Register(name, Email(), "hashed-password"));
    }

    [Fact]
    public void IssueRefreshToken_ThenValidate_IsValid()
    {
        var user = User.Register("Ana", Email(), "hashed-password");

        user.IssueRefreshToken("token-123", expirationDays: 7);

        Assert.True(user.IsRefreshTokenValid("token-123"));
    }

    [Fact]
    public void RevokeRefreshToken_MakesItInvalid()
    {
        var user = User.Register("Ana", Email(), "hashed-password");
        user.IssueRefreshToken("token-123", expirationDays: 7);

        user.RevokeRefreshToken("token-123");

        Assert.False(user.IsRefreshTokenValid("token-123"));
    }

    [Fact]
    public void IsRefreshTokenValid_ForUnknownToken_ReturnsFalse()
    {
        var user = User.Register("Ana", Email(), "hashed-password");

        Assert.False(user.IsRefreshTokenValid("never-issued"));
    }

    [Fact]
    public void RecordLogin_SetsLastLoginAndRaisesDomainEvent()
    {
        var user = User.Register("Ana", Email(), "hashed-password");

        user.RecordLogin();

        Assert.NotNull(user.LastLoginAtUtc);
        Assert.Contains(user.DomainEvents, e => e is UserLoggedInDomainEvent);
    }
}
