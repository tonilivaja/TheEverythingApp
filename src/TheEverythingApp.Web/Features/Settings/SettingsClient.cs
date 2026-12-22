using System.Net.Http.Json;
using TheEverythingApp.Contracts.Features.Auth;
using TheEverythingApp.Contracts.Features.Data;
using TheEverythingApp.Web.Common;

namespace TheEverythingApp.Web.Features.Settings;

// Calls for the Settings page: the password change and the data import. Every method throws ApiException
// when the call fails. The export is a plain link (ExportUrl), so the browser saves the file itself.
public class SettingsClient
{
	private readonly HttpClient _http;

	public SettingsClient(HttpClient http)
	{
		_http = http;
	}

	public Task ChangePasswordAsync(ChangePasswordRequest request) =>
		SendAsync(() => _http.PostAsJsonAsync("api/auth/change-password", request));

	public async Task<ImportResult> ImportAsync(ImportRequest request)
	{
		var response = await SendAsync(() => _http.PostAsJsonAsync("api/data/import", request));
		return (await response.Content.ReadFromJsonAsync<ImportResult>())!;
	}

	public static string ExportUrl(DateOnly? from, DateOnly? to)
	{
		var query = new List<string>();
		if (from.HasValue)
			query.Add($"from={LocalDate.ToQuery(from.Value)}");
		if (to.HasValue)
			query.Add($"to={LocalDate.ToQuery(to.Value)}");
		return "api/data/export" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
	}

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

		await ApiException.EnsureSuccessAsync(response);
		return response;
	}
}
