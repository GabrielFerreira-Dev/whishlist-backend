public sealed record WishlistCreatedDomainEvent(WishlistId WishlistId, UserId OwnerId, DateTime OccurredOnUtc) : IDomainEvent;

public sealed record ItemAddedToWishlistDomainEvent(WishlistId WishlistId, ItemId ItemId, DateTime OccurredOnUtc) : IDomainEvent;

public sealed record ItemPurchasedDomainEvent(WishlistId WishlistId, ItemId ItemId, DateTime OccurredOnUtc) : IDomainEvent;
