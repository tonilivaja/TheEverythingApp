using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TheEverythingApp.Contracts.Features.Auth;

namespace TheEverythingApp.Web.Features.Auth;

// The jwt cookie is httpOnly, so the app cannot read it. The signed-in user is whatever
// GET api/auth/me returns; the browser sends the cookie with that request.
public class CookieAuthenticationStateProvider : AuthenticationStateProvider
{
	private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

	private readonly HttpClient _http;
	private Task<AuthenticationState>? _state;

	public CookieAuthenticationStateProvider(HttpClient http)
	{
		_http = http;
	}

	public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadStateAsync();

	// Returns null on success, otherwise the message to show.
	public async Task<string?> LoginAsync(LoginRequest request)
	{
		var response = await _http.PostAsJsonAsync("api/auth/login", request);
		if (response.StatusCode == HttpStatusCode.Unauthorized)
			return "Invalid username or password.";
		if (!response.IsSuccessStatusCode)
			return $"Login failed ({(int)response.StatusCode}).";

		SetState(LoadStateAsync());
		return null;
	}

	// Registers and then logs in, because register does not set the cookie.
	// Returns null on success, otherwise the message to show.
	public async Task<string?> RegisterAsync(RegisterRequest request)
	{
		var response = await _http.PostAsJsonAsync("api/auth/register", request);
		if (response.StatusCode == HttpStatusCode.Conflict)
			return $"The username '{request.Username}' is already taken.";
		if (!response.IsSuccessStatusCode)
			return $"Registration failed ({(int)response.StatusCode}).";

		return await LoginAsync(new LoginRequest(request.Username, request.Password));
	}

	public async Task LogoutAsync()
	{
		// Logout returns 401 when the session has already expired; the user is signed out either way.
		await _http.PostAsync("api/auth/logout", null);
		MarkSignedOut();
	}

	// Called when an API call returns 401: the session has expired.
	public void MarkSignedOut() => SetState(Task.FromResult(Anonymous));

	private void SetState(Task<AuthenticationState> state)
	{
		_state = state;
		NotifyAuthenticationStateChanged(state);
	}

	private async Task<AuthenticationState> LoadStateAsync()
	{
		try
		{
			var response = await _http.GetAsync("api/auth/me");
			if (!response.IsSuccessStatusCode)
				return Anonymous;

			var user = await response.Content.ReadFromJsonAsync<UserResponse>();
			if (user is null)
				return Anonymous;

			var identity = new ClaimsIdentity(
				[
					new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
					new Claim(ClaimTypes.Name, user.Username)
				],
				authenticationType: "jwt-cookie");
			return new AuthenticationState(new ClaimsPrincipal(identity));
		}
		catch (HttpRequestException)
		{
			// The API cannot be reached (no network, or the container is not running).
			return Anonymous;
		}
	}
}
