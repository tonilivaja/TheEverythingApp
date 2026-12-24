using Microsoft.EntityFrameworkCore;
using TheEverythingApp.Application.Common;
using TheEverythingApp.Application.Features.Auth;
using TheEverythingApp.Contracts.Features.Auth;
using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Infrastructure.Features.Auth;

public class AuthService : IAuthService
{
	private readonly AppDbContext _context;

	public AuthService(AppDbContext context)
	{
		_context = context;
	}

	public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
	{
		if (await _context.Users.AnyAsync(u => u.Username == request.Username))
			throw new RuleViolationException($"Username '{request.Username}' is already taken.");

		var user = new User
		{
			Username = request.Username,
			PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
		};

		_context.Users.Add(user);
		await _context.SaveChangesAsync();

		return new AuthResponse(user.Username);
	}

	public async Task<LoginResult?> LoginAsync(LoginRequest request)
	{
		var user = await _context.Users
			.AsNoTracking()
			.SingleOrDefaultAsync(u => u.Username == request.Username);

		if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
			return null;

		return new LoginResult(user.Id, user.Username);
	}

	public async Task<UserResponse?> GetCurrentUserAsync(int userId)
	{
		var user = await _context.Users
			.AsNoTracking()
			.SingleOrDefaultAsync(u => u.Id == userId);

		return user is null ? null : new UserResponse(user.Id, user.Username);
	}

	public async Task<bool?> ChangePasswordAsync(int userId, ChangePasswordRequest request)
	{
		var user = await _context.Users.SingleOrDefaultAsync(u => u.Id == userId);
		if (user is null)
			return null;

		if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
			return false;

		user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
		await _context.SaveChangesAsync();
		return true;
	}
}