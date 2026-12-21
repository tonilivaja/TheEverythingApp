using TheEverythingApp.Contracts.Features.Auth;

namespace TheEverythingApp.Application.Features.Auth;

public interface IAuthService
{
	Task<AuthResponse> RegisterAsync(RegisterRequest request);
	Task<LoginResult?> LoginAsync(LoginRequest request);
	Task<UserResponse?> GetCurrentUserAsync(int userId);
}
