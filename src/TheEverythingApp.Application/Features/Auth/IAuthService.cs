using TheEverythingApp.Contracts.Features.Auth;

namespace TheEverythingApp.Application.Features.Auth;

public interface IAuthService
{
	Task<AuthResponse> RegisterAsync(RegisterRequest request);
	Task<LoginResult?> LoginAsync(LoginRequest request);
	Task<UserResponse?> GetCurrentUserAsync(int userId);
	// Null when the user does not exist, false when the current password is wrong.
	Task<bool?> ChangePasswordAsync(int userId, ChangePasswordRequest request);
}
