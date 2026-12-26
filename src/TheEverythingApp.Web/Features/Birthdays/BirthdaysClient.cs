using System.Net;
using System.Net.Http.Json;
using TheEverythingApp.Contracts.Features.Birthdays;
using TheEverythingApp.Web.Common;

namespace TheEverythingApp.Web.Features.Birthdays;

// Calls to /api/birthdays. Every method throws ApiException when the call fails.
public class BirthdaysClient
{
	private readonly HttpClient _http;

	public BirthdaysClient(HttpClient http)
	{
		_http = http;
	}

	public async Task<List<BirthdayResponse>> GetAllAsync()
	{
		var response = await SendAsync(() => _http.GetAsync("api/birthdays"));
		return (await response.Content.ReadFromJsonAsync<List<BirthdayResponse>>())!;
	}

	public async Task<BirthdayResponse> CreateAsync(CreateBirthdayRequest request)
	{
		var response = await SendAsync(() => _http.PostAsJsonAsync("api/birthdays", request));
		return (await response.Content.ReadFromJsonAsync<BirthdayResponse>())!;
	}

	public async Task<BirthdayResponse> UpdateAsync(int id, UpdateBirthdayRequest request)
	{
		var response = await SendAsync(() => _http.PutAsJsonAsync($"api/birthdays/{id}", request));
		return (await response.Content.ReadFromJsonAsync<BirthdayResponse>())!;
	}

	public Task DeleteAsync(int id) => SendAsync(() => _http.DeleteAsync($"api/birthdays/{id}"));

	private static async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> send)
	{
		HttpResponseMessage response;
		try
		{
			response = await send();
		}
		catch (HttpRequestException)
		{
			throw new ApiException("The server cannot be reached. Check the network connection.");
		}

		// A birthday that was deleted in the meantime, for example on another device.
		if (response.StatusCode == HttpStatusCode.NotFound)
			throw new ApiException("This birthday no longer exists. Reload the page.");

		await ApiException.EnsureSuccessAsync(response);
		return response;
	}
}
