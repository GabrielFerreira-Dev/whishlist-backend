using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

// Controller fino: só traduz HTTP <-> Command/Query e devolve o Result como ActionResult.
// Nenhuma regra de negócio mora aqui — isso está inteiro nos handlers da Application.
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly RegisterUserCommandHandler _registerHandler;
    private readonly LoginCommandHandler _loginHandler;
    private readonly RefreshTokenCommandHandler _refreshHandler;
    private readonly LogoutCommandHandler _logoutHandler;
    private readonly GetUserProfileQueryHandler _getProfileHandler;

    public AuthController(
        RegisterUserCommandHandler registerHandler,
        LoginCommandHandler loginHandler,
        RefreshTokenCommandHandler refreshHandler,
        LogoutCommandHandler logoutHandler,
        GetUserProfileQueryHandler getProfileHandler)
    {
        _registerHandler = registerHandler;
        _loginHandler = loginHandler;
        _refreshHandler = refreshHandler;
        _logoutHandler = logoutHandler;
        _getProfileHandler = getProfileHandler;
    }

    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register([FromBody] RegisterRequest request)
    {
        var result = await _registerHandler.HandleAsync(
            new RegisterUserCommand(request.Name, request.Email, request.Password, request.PasswordConfirmation));

        if (result.IsFailure) return result.ToProblem(this);
        return CreatedAtAction(nameof(Me), UserResponse.From(result.Value));
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> Login([FromBody] LoginRequest request)
    {
        var result = await _loginHandler.HandleAsync(new LoginCommand(request.Email, request.Password));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(TokenResponse.From(result.Value));
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<TokenResponse>> Refresh([FromBody] RefreshTokenRequest request)
    {
        var result = await _refreshHandler.HandleAsync(new RefreshTokenCommand(request.RefreshToken));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(TokenResponse.From(result.Value));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
    {
        var result = await _logoutHandler.HandleAsync(new LogoutCommand(request.RefreshToken));
        return result.ToActionResult(this);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await _getProfileHandler.HandleAsync(new GetUserProfileQuery(userId));
        if (result.IsFailure) return result.ToProblem(this);
        return Ok(UserResponse.From(result.Value));
    }
}
