using Xunit;

public class WishlistTests
{
    private static UserId Owner() => UserId.New();

    [Fact]
    public void Create_WithValidName_RaisesWishlistCreatedDomainEvent()
    {
        var wishlist = Wishlist.Create(Owner(), "Aniversario", "Lista de presentes");

        Assert.Contains(wishlist.DomainEvents, e => e is WishlistCreatedDomainEvent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutName_Throws(string name)
    {
        Assert.Throws<DomainException>(() => Wishlist.Create(Owner(), name, null));
    }

    [Fact]
    public void AddItem_AddsItemAndRaisesDomainEvent()
    {
        var wishlist = Wishlist.Create(Owner(), "Aniversario", null);

        var item = wishlist.AddItem("Livro", Money.Create(50m), null, null);

        Assert.Single(wishlist.Items);
        Assert.Equal(item.Id, wishlist.Items.Single().Id);
        Assert.Contains(wishlist.DomainEvents, e => e is ItemAddedToWishlistDomainEvent);
    }

    [Fact]
    public void UpdateItem_ForUnknownItemId_Throws()
    {
        var wishlist = Wishlist.Create(Owner(), "Aniversario", null);

        Assert.Throws<DomainException>(() =>
            wishlist.UpdateItem(ItemId.New(), "Novo nome", Money.Create(10m), null, null));
    }

    [Fact]
    public void RemoveItem_RemovesFromCollection()
    {
        var wishlist = Wishlist.Create(Owner(), "Aniversario", null);
        var item = wishlist.AddItem("Livro", Money.Create(50m), null, null);

        wishlist.RemoveItem(item.Id);

        Assert.Empty(wishlist.Items);
    }

    [Fact]
    public void IsOwnedBy_ForOwner_ReturnsTrue()
    {
        var ownerId = Owner();
        var wishlist = Wishlist.Create(ownerId, "Aniversario", null);

        Assert.True(wishlist.IsOwnedBy(ownerId));
        Assert.False(wishlist.IsOwnedBy(UserId.New()));
    }

    [Fact]
    public void GeneratePublicShareLink_MakesWishlistPublic()
    {
        var wishlist = Wishlist.Create(Owner(), "Aniversario", null);

        wishlist.GeneratePublicShareLink();

        Assert.True(wishlist.IsPublic);
        Assert.NotNull(wishlist.PublicShareToken);
    }
}
