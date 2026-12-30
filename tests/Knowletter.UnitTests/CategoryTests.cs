using Knowletter.Domain.Common;
using Knowletter.Domain.Events;

namespace Knowletter.UnitTests;

public class CategoryTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static ProductDetails Product(decimal price, decimal shipping = 0) =>
        new("Micro-ondas", null, null, null, null, price, shipping);

    private static (GiftEvent Event, Category Category) Microwave()
    {
        var giftEvent = GiftEvent.Create(Guid.NewGuid(), "Casamento", null, null, null, Now);
        var category = giftEvent.AddCategory("Micro-ondas", Now);
        category.AddOption(Product(600), Now);
        category.AddOption(Product(700), Now);
        category.AddOption(Product(750, 50), Now);
        return (giftEvent, category);
    }

    [Fact]
    public void Goal_is_the_average_of_options_including_shipping()
    {
        var (_, category) = Microwave();

        Assert.Equal(700m, category.Goal);
    }

    [Fact]
    public void Money_contribution_moves_the_bar_and_freezes_the_goal()
    {
        var (_, category) = Microwave();

        category.ContributeMoney("Ana", null, 210, Now);
        category.AddOption(Product(5000), Now);

        Assert.Equal(700m, category.Goal);
        Assert.Equal(30, category.ProgressPercent);
        Assert.Equal(490m, category.Remaining);
    }

    [Fact]
    public void Cannot_contribute_more_than_what_is_left()
    {
        var (_, category) = Microwave();
        category.ContributeMoney("Ana", null, 600, Now);

        Assert.Throws<DomainException>(() => category.ContributeMoney("Bia", null, 101, Now));
    }

    [Fact]
    public void Reaching_the_goal_closes_the_category()
    {
        var (_, category) = Microwave();

        category.ContributeMoney("Ana", null, 700, Now);

        Assert.Equal(CategoryStatus.Funded, category.Status);
        Assert.Equal(100, category.ProgressPercent);
        Assert.Throws<DomainException>(() => category.RegisterPurchase(category.Options.First().Id, "Bia", null, Now));
    }

    [Fact]
    public void Purchase_closes_a_partially_funded_category()
    {
        var (_, category) = Microwave();
        category.ContributeMoney("Ana", null, 280, Now);

        category.RegisterPurchase(category.Options.First().Id, "Bia", null, Now);

        Assert.Equal(CategoryStatus.Purchased, category.Status);
        Assert.Equal(100, category.ProgressPercent);
        Assert.Equal(280m, category.Raised);
        Assert.Throws<DomainException>(() => category.ContributeMoney("Caio", null, 1, Now));
    }

    [Fact]
    public void Cancelling_reopens_the_category_and_releases_the_goal()
    {
        var (_, category) = Microwave();
        var purchase = category.RegisterPurchase(category.Options.First().Id, "Bia", null, Now);

        category.CancelContribution(purchase.Id);
        category.AddOption(Product(1500), Now);

        Assert.Equal(CategoryStatus.Open, category.Status);
        Assert.Equal(900m, category.Goal);
        Assert.Throws<DomainException>(() => category.ConfirmContribution(purchase.Id));
    }

    [Fact]
    public void Purchased_option_cannot_be_removed()
    {
        var (_, category) = Microwave();
        var option = category.Options.First();
        category.RegisterPurchase(option.Id, "Bia", null, Now);

        Assert.Throws<DomainException>(() => category.RemoveOption(option.Id));
    }

    [Fact]
    public void Event_progress_is_weighted_by_value_and_ignores_empty_categories()
    {
        var (giftEvent, microwave) = Microwave();
        var fridge = giftEvent.AddCategory("Geladeira", Now);
        fridge.AddOption(Product(2100), Now);
        giftEvent.AddCategory("Sem opções", Now);

        microwave.ContributeMoney("Ana", null, 700, Now);

        Assert.Equal(25, giftEvent.ProgressPercent);
    }

    [Fact]
    public void Option_link_must_be_http()
    {
        var (_, category) = Microwave();

        Assert.Throws<DomainException>(() => category.AddOption(Product(10) with { Url = "javascript:alert(1)" }, Now));
    }
}
