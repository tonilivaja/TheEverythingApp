using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Application.Features.Auth;
using TheEverythingApp.Contracts.Features.Auth;

namespace TheEverythingApp.WebAPI.Features.Auth;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
	private readonly IAuthService _authService;
	private readonly IJwtService _jwtService;

	public AuthController(IAuthService authService, IJwtService jwtService)
	{
		_authService = authService;
		_jwtService = jwtService;
	}

	[HttpPost("register")]
	public async Task<IActionResult> Register(RegisterRequest request)
	{
		try
		{
			var response = await _authService.RegisterAsync(request);
			return Ok(response);
		}
		catch (RuleViolationException ex)
		{
			return Conflict(new { message = ex.Message });
		}
	}

	[HttpPost("login")]
	public async Task<IActionResult> Login(LoginRequest request)
	{
		var loginResult = await _authService.LoginAsync(request);
		if (loginResult is null)
			return Unauthorized(new { message = "Invalid username or password." });

		var token = _jwtService.GenerateToken(loginResult);
		SetJwtCookie(token);

		return Ok(new { username = loginResult.Username });
	}

	[Authorize]
	[HttpGet("me")]
	public async Task<IActionResult> Me()
	{
		var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
		if (!int.TryParse(userIdClaim, out var userId))
			return Unauthorized();

		var user = await _authService.GetCurrentUserAsync(userId);
		return user is null ? Unauthorized() : Ok(user);
	}

	// Sessions that are already signed in stay valid until their token expires.
	[Authorize]
	[HttpPost("change-password")]
	public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
	{
		var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
		if (!int.TryParse(userIdClaim, out var userId))
			return Unauthorized();

		var changed = await _authService.ChangePasswordAsync(userId, request);
		return changed switch
		{
			null => Unauthorized(),
			false => BadRequest(new { message = "The current password is wrong." }),
			true => NoContent()
		};
	}

	[Authorize]
	[HttpPost("logout")]
	public IActionResult Logout()
	{
		Response.Cookies.Delete("jwt");
		return NoContent();
	}

	// ── Helpers ──────────────────────────────────────────────────────────────

	private void SetJwtCookie(string token)
	{
		Response.Cookies.Append("jwt", token, new CookieOptions
		{
			HttpOnly = true,
			Secure = true,
			SameSite = SameSiteMode.Strict,
			// The same lifetime as the token (Jwt:ExpiryMinutes, 60 days).
			Expires = DateTimeOffset.UtcNow.AddDays(60)
		});
	}
}
