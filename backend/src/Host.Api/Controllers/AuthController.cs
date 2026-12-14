using Fashire.Host.Api.Infrastructure;
using Fashire.Modules.Identity.Services;
using Fashire.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Fashire.Host.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Tags("1. Auth")]
public sealed class AuthController(AuthService auth, ICurrentUser me) : ControllerBase
{
    /// <summary>Sends an SMS code. In sandbox mode the code is always 12345.</summary>
    [HttpPost("send-otp"), AllowAnonymous]
    public async Task<ActionResult> SendOtp(SendOtpRequest req, CancellationToken ct) => (await auth.SendOtpAsync(req, ct)).ToActionResult();

    /// <summary>Verifies the code. New users must pass role (Designer | Client) and optionally fullName.</summary>
    [HttpPost("verify-otp"), AllowAnonymous]
    public async Task<ActionResult> VerifyOtp(VerifyOtpRequest req, CancellationToken ct) => (await auth.VerifyOtpAsync(req, ct)).ToActionResult();

    /// <summary>One-click demo login as a seeded user (Auth:EnableDemoLogin must be true).</summary>
    [HttpPost("demo-login"), AllowAnonymous]
    public async Task<ActionResult> DemoLogin(DemoLoginRequest req, CancellationToken ct) => (await auth.DemoLoginAsync(req, ct)).ToActionResult();

    /// <summary>Rotates the refresh token and returns a new access token (access tokens live 60 minutes).</summary>
    [HttpPost("refresh"), AllowAnonymous]
    public async Task<ActionResult> Refresh(RefreshRequest req, CancellationToken ct) => (await auth.RefreshAsync(req, ct)).ToActionResult();

    /// <summary>Revokes the refresh token.</summary>
    [HttpPost("logout"), AllowAnonymous]
    public async Task<ActionResult> Logout(RefreshRequest req, CancellationToken ct) => (await auth.LogoutAsync(req, ct)).ToActionResult();

    [HttpGet("me"), Authorize]
    public async Task<ActionResult> Me(CancellationToken ct) => (await auth.GetMeAsync(me.Id, ct)).ToActionResult();
}
