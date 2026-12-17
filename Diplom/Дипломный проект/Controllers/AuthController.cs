using CinemaAggregator.Dtos;
using CinemaAggregator.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;

namespace CinemaAggregator.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    public AuthController(AuthService auth) => _auth = auth;

    [HttpPost("register/email")]
    public async Task<IActionResult> RegisterEmail(RegisterEmailRequest req)
    {
        try { return StatusCode(201, new { userId = await _auth.RegisterByEmailAsync(req) }); }
        catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpPost("register/phone")]
    public async Task<IActionResult> RegisterPhone(RegisterPhoneRequest req)
    {
        try { return StatusCode(201, new { userId = await _auth.RegisterByPhoneAsync(req) }); }
        catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpPost("verify")]
    public async Task<IActionResult> Verify(VerifyCodeRequest req)
    {
        try { await _auth.VerifyCodeAsync(req); return Ok(new { status = "confirmed" }); }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req)
    {
        try
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var ua = Request.Headers.UserAgent.ToString();
            return Ok(await _auth.LoginAsync(req, ip, ua));
        }
        catch (UnauthorizedAccessException ex) { return Unauthorized(new { error = ex.Message }); }
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest req)
    {
        try { return Ok(await _auth.RefreshAsync(req)); }
        catch (UnauthorizedAccessException ex) { return Unauthorized(new { error = ex.Message }); }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(LogoutRequest req)
    {
        await _auth.LogoutAsync(req);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest req)
    {
        await _auth.ForgotPasswordAsync(req);
        return Ok(new { status = "ok" });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest req)
    {
        try { await _auth.ResetPasswordAsync(req); return Ok(new { status = "ok" }); }
        catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                  ?? User.FindFirst("sub")?.Value;
        return Ok(new
        {
            id = sub,
            email = User.FindFirst(JwtRegisteredClaimNames.Email)?.Value,
            username = User.FindFirst("username")?.Value,
            role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
        });
    }
}