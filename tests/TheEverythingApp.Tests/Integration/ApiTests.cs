using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TheEverythingApp.Contracts.Features.Auth;
using TheEverythingApp.Contracts.Features.Birthdays;
using TheEverythingApp.Contracts.Features.Body;

namespace TheEverythingApp.Tests.Integration;

// Requests through the whole API: routing, the cookie authentication, validation and the error responses.
public class ApiTests
{
	private ApiFactory _factory = null!;
	private HttpClient _client = null!;

	[OneTimeSetUp]
	public void StartApi()
	{
		_factory = new ApiFactory(TestDatabase.ConnectionString);
		_factory.EnsureDatabase();
	}

	[OneTimeTearDown]
	public async Task StopApiAsync() => await _factory.DisposeAsync();

	[SetUp]
	public async Task NewClientAsync()
	{
		await TestDatabase.ResetAsync();
		_client = _factory.CreateClient();
	}

	[TearDown]
	public void DisposeClient() => _client.Dispose();

	[Test]
	public async Task Endpoints_need_the_cookie()
	{
		var response = await _client.GetAsync("api/habits");

		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
	}

	[Test]
	public async Task Login_sets_an_httponly_cookie_that_signs_in_the_next_requests()
	{
		var login = await RegisterAndLoginAsync();

		var setCookie = login.Headers.GetValues("Set-Cookie").Single();
		Assert.That(setCookie, Does.StartWith("jwt="));
		Assert.That(setCookie, Does.Contain("httponly").IgnoreCase);
		Assert.That(setCookie, Does.Contain("secure").IgnoreCase);
		Assert.That(await login.Content.ReadAsStringAsync(), Does.Not.Contain(Token(login)));

		var me = await _client.GetFromJsonAsync<UserResponse>("api/auth/me");
		Assert.That(me!.Username, Is.EqualTo("tester"));
	}

	[Test]
	public async Task A_bearer_header_is_ignored()
	{
		var login = await RegisterAndLoginAsync();
		using var other = _factory.CreateClient();
		Assert.That((await other.GetAsync("api/auth/me")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "The second client must not have the cookie.");
		other.DefaultRequestHeaders.Authorization = new("Bearer", Token(login));

		var response = await other.GetAsync("api/auth/me");

		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
	}

	[Test]
	public async Task Wrong_password_is_401_with_a_message()
	{
		await RegisterAndLoginAsync();

		var response = await _client.PostAsJsonAsync("api/auth/login", new LoginRequest("tester", "wrong-password"));

		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
		Assert.That(await MessageAsync(response), Is.EqualTo("Invalid username or password."));
	}

	[Test]
	public async Task An_unknown_api_path_is_404()
	{
		await RegisterAndLoginAsync();

		var response = await _client.GetAsync("api/does-not-exist");

		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
	}

	[Test]
	public async Task A_rule_violation_is_409_with_the_message()
	{
		await RegisterAndLoginAsync();
		await _client.PostAsJsonAsync("api/body/measures", new CreateBodyMeasureRequest("Weight", "kg"));

		var response = await _client.PostAsJsonAsync("api/body/measures", new CreateBodyMeasureRequest("weight", "kg"));

		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
		Assert.That(await MessageAsync(response), Is.EqualTo("A measure named 'weight' already exists."));
	}

	[Test]
	public async Task A_field_limit_is_400_with_the_validation_message()
	{
		await RegisterAndLoginAsync();

		var response = await _client.PostAsJsonAsync("api/body/measures", new CreateBodyMeasureRequest("W", "kg"));

		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
		Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("Name must be at least 2 characters."));
	}

	[Test]
	public async Task A_birthday_on_a_date_that_does_not_exist_is_400_with_the_message()
	{
		await RegisterAndLoginAsync();

		var response = await _client.PostAsJsonAsync("api/birthdays", new CreateBirthdayRequest("Anna", 2, 30, null, null));

		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
		Assert.That(await MessageAsync(response), Is.EqualTo("30 February does not exist."));
	}

	[Test]
	public async Task A_created_measure_is_201_with_its_location()
	{
		await RegisterAndLoginAsync();

		var response = await _client.PostAsJsonAsync("api/body/measures", new CreateBodyMeasureRequest("Weight", "kg"));
		var measure = await response.Content.ReadFromJsonAsync<BodyMeasureResponse>();

		Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
		Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo($"/api/Body/measures/{measure!.Id}").IgnoreCase);
	}

	private async Task<HttpResponseMessage> RegisterAndLoginAsync()
	{
		var register = await _client.PostAsJsonAsync("api/auth/register", new RegisterRequest("tester", "secret1"));
		Assert.That(register.StatusCode, Is.EqualTo(HttpStatusCode.OK));

		var login = await _client.PostAsJsonAsync("api/auth/login", new LoginRequest("tester", "secret1"));
		Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK));
		return login;
	}

	// The token from the jwt cookie of a login response.
	private static string Token(HttpResponseMessage login) =>
		login.Headers.GetValues("Set-Cookie").Single().Split(';')[0]["jwt=".Length..];

	internal static async Task<string?> MessageAsync(HttpResponseMessage response)
	{
		using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
		return json.RootElement.GetProperty("message").GetString();
	}
}
