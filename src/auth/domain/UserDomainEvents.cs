public sealed record UserRegisteredDomainEvent(UserId UserId, DateTime OccurredOnUtc) : IDomainEvent;

public sealed record UserLoggedInDomainEvent(UserId UserId, DateTime OccurredOnUtc) : IDomainEvent;
