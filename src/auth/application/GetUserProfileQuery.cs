public sealed record GetUserProfileQuery(Guid UserId) : IQuery<UserProfileResult>;

public sealed class GetUserProfileQueryHandler : IQueryHandler<GetUserProfileQuery, UserProfileResult>
{
    private readonly IUserRepository _userRepository;

    public GetUserProfileQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<UserProfileResult>> HandleAsync(GetUserProfileQuery query, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(UserId.From(query.UserId), cancellationToken);
        if (user is null)
            return Result.Failure<UserProfileResult>("User not found.", ResultErrorType.NotFound);

        return Result.Success(UserProfileResult.FromDomain(user));
    }
}
