using Xunit;

public class MoneyTests
{
    [Fact]
    public void Create_WithNegativeAmount_Throws()
    {
        Assert.Throws<DomainException>(() => Money.Create(-1m));
    }

    [Fact]
    public void Create_NormalizesCurrencyToUpperInvariant()
    {
        var money = Money.Create(10m, "brl");

        Assert.Equal("BRL", money.Currency);
    }

    [Fact]
    public void TwoMoneyValuesWithSameAmountAndCurrency_AreEqual()
    {
        Assert.Equal(Money.Create(10m, "BRL"), Money.Create(10m, "BRL"));
    }
}
