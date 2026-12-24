using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TheEverythingApp.Infrastructure.Persistence;

namespace TheEverythingApp.Tests.Integration;

// The WebAPI in memory (no port), with the given connection string instead of the one in appsettings.Development.json.
public class ApiFactory : WebApplicationFactory<Program>
{
	private readonly string _connectionString;

	public ApiFactory(string connectionString)
	{
		_connectionString = connectionString;
		// The jwt cookie is Secure, so the client must use https.
		ClientOptions.BaseAddress = new Uri("https://localhost");
	}

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		builder.UseEnvironment("Development");
		builder.UseSetting("ConnectionStrings:Default", _connectionString);
	}

	// Fails before any request when the API would use another database than the one given, so a test can never
	// write to the app's own database.
	public void EnsureDatabase()
	{
		using var scope = Services.CreateScope();
		var actual = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetConnectionString();
		if (actual != _connectionString)
			throw new InvalidOperationException($"The API uses another database than the test database: {actual}");
	}
}
