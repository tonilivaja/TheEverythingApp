using System.Net;
using System.Net.Http.Json;
using TheEverythingApp.Contracts.Features.Auth;

namespace TheEverythingApp.Tests.Integration;

// The API with a database that cannot be reached: a database error becomes 500 with the general message.
public class ServerErrorTests
{
	// Nothing listens on port 1, so the connection fails at once.
	private const string NoDatabase = "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=2";

	private ApiFactory _factory = null!;

	[OneTimeSetUp]
	public void StartApi()
	{
		_factory = new ApiFactory(NoDatabase);
		_factory.EnsureDatabase();
	}

	[OneTimeTearDown]
	public async Task StopApiAsync() => await _factory.DisposeAsync();

	// Before RuleViolationException, the register endpoint caught EF Core's InvalidOperationException for the failed
	// connection and returned it as 409.
	[TestCase("api/auth/register")]
	[TestCase("api/auth/login")]
	public async Task A_database_error_is_500_with_the_general_message(string path)
	{
		using var client = _factory.CreateClient();

		var response = await client.PostAsJsonAsync(path, new RegisterRequest("tester", "secret1"));

		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
		Assert.That(await ApiTests.MessageAsync(response), Is.EqualTo(Program.ServerErrorMessage));
	}
}
