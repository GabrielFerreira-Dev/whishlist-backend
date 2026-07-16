using Xunit;

public class EmailAddressTests
{
    [Theory]
    [InlineData("ana@example.com")]
    [InlineData("  Ana@Example.com  ")]
    public void Create_WithValidValue_NormalizesAndSucceeds(string input)
    {
        var email = EmailAddress.Create(input);

        Assert.Equal("ana@example.com", email.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    [InlineData("missing-domain@")]
    public void Create_WithInvalidValue_Throws(string input)
    {
        Assert.Throws<DomainException>(() => EmailAddress.Create(input));
    }

    [Fact]
    public void TwoEmailsWithSameValue_AreEqual()
    {
        var a = EmailAddress.Create("ana@example.com");
        var b = EmailAddress.Create("ANA@EXAMPLE.COM");

        Assert.Equal(a, b);
    }
}
