public interface ITokenService
{
    string GenerateAccessToken(User user);
    string GenerateRefreshTokenValue();
}
