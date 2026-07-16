using Xunit;

public class AddItemCommandHandlerTests
{
    [Fact]
    public async Task HandleAsync_ForExistingWishlist_AddsItemAndPersistsAggregate()
    {
        var repository = new FakeWishlistRepository();
        var wishlist = Wishlist.Create(UserId.New(), "Aniversario", null);
        await repository.AddAsync(wishlist);
        var handler = new AddItemCommandHandler(repository);

        var result = await handler.HandleAsync(new AddItemCommand(wishlist.Id.Value, "Livro", 50m, "BRL", null, null));

        Assert.True(result.IsSuccess);
        var persisted = await repository.GetByIdAsync(wishlist.Id);
        Assert.Single(persisted!.Items);
    }

    [Fact]
    public async Task HandleAsync_ForUnknownWishlist_ReturnsNotFound()
    {
        var handler = new AddItemCommandHandler(new FakeWishlistRepository());

        var result = await handler.HandleAsync(new AddItemCommand(Guid.NewGuid(), "Livro", 50m, "BRL", null, null));

        Assert.True(result.IsFailure);
        Assert.Equal(ResultErrorType.NotFound, result.ErrorType);
    }

    [Fact]
    public async Task HandleAsync_WithNegativePrice_ReturnsValidationFailure()
    {
        var repository = new FakeWishlistRepository();
        var wishlist = Wishlist.Create(UserId.New(), "Aniversario", null);
        await repository.AddAsync(wishlist);
        var handler = new AddItemCommandHandler(repository);

        var result = await handler.HandleAsync(new AddItemCommand(wishlist.Id.Value, "Livro", -10m, "BRL", null, null));

        Assert.True(result.IsFailure);
        Assert.Equal(ResultErrorType.Validation, result.ErrorType);
    }
}
