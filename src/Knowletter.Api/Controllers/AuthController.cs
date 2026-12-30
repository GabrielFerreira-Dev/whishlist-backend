using Knowletter.Application.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Knowletter.Api.Controllers;

public sealed record RegisterRequest(string Name, string Email, string Password);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
public sealed record ForgotPasswordRequest(string Email);
public sealed record ResetPasswordRequest(string Token, string Password);

[Route("api/auth")]
public sealed class AuthController(AuthService auth) : ApiControllerBase
{
    [AllowAnonymous, EnableRateLimiting("auth"), HttpPost("register")]
    public async Task<ActionResult<Session>> Register(RegisterRequest r, CancellationToken ct) =>
        FromResult(await auth.RegisterAsync(r.Name, r.Email, r.Password, ct));

    [AllowAnonymous, EnableRateLimiting("auth"), HttpPost("login")]
    public async Task<ActionResult<Session>> Login(LoginRequest r, CancellationToken ct) =>
        FromResult(await auth.LoginAsync(r.Email, r.Password, ct));

    [AllowAnonymous, HttpPost("refresh")]
    public async Task<ActionResult<Session>> Refresh(RefreshRequest r, CancellationToken ct) =>
        FromResult(await auth.RefreshAsync(r.RefreshToken, ct));

    [AllowAnonymous, HttpPost("logout")]
    public async Task<ActionResult> Logout(RefreshRequest r, CancellationToken ct) =>
        FromResult(await auth.LogoutAsync(r.RefreshToken, ct));

    [AllowAnonymous, EnableRateLimiting("auth"), HttpPost("forgot-password")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordRequest r, CancellationToken ct) =>
        FromResult(await auth.RequestPasswordResetAsync(r.Email, ct));

    [AllowAnonymous, EnableRateLimiting("auth"), HttpPost("reset-password")]
    public async Task<ActionResult> ResetPassword(ResetPasswordRequest r, CancellationToken ct) =>
        FromResult(await auth.ResetPasswordAsync(r.Token, r.Password, ct));

    [HttpGet("me")]
    public async Task<ActionResult<UserProfile>> Me(CancellationToken ct) =>
        FromResult(await auth.GetProfileAsync(UserId, ct));
}
