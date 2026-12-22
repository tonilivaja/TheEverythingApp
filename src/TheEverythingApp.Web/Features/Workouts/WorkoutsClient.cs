using System.Net;
using System.Net.Http.Json;
using TheEverythingApp.Contracts.Features.Workouts;
using TheEverythingApp.Web.Common;

namespace TheEverythingApp.Web.Features.Workouts;

// Calls to /api/workouts. Every method throws ApiException when the call fails.
public class WorkoutsClient
{
	private readonly HttpClient _http;

	public WorkoutsClient(HttpClient http)
	{
		_http = http;
	}

	// ── Types ──

	public Task<List<WorkoutTypeResponse>> GetTypesAsync(bool includeInactive) =>
		GetAsync<List<WorkoutTypeResponse>>($"api/workouts/types?includeInactive={includeInactive}");

	public async Task<WorkoutTypeResponse> CreateTypeAsync(CreateWorkoutTypeRequest request)
	{
		var response = await SendAsync(() => _http.PostAsJsonAsync("api/workouts/types", request));
		return (await response.Content.ReadFromJsonAsync<WorkoutTypeResponse>())!;
	}

	public async Task<WorkoutTypeResponse> UpdateTypeAsync(int id, UpdateWorkoutTypeRequest request)
	{
		var response = await SendAsync(() => _http.PutAsJsonAsync($"api/workouts/types/{id}", request));
		return (await response.Content.ReadFromJsonAsync<WorkoutTypeResponse>())!;
	}

	public Task DeleteTypeAsync(int id) => SendAsync(() => _http.DeleteAsync($"api/workouts/types/{id}"));

	// ── Workouts ──

	public Task<List<WorkoutResponse>> GetWorkoutsAsync(DateOnly? from, DateOnly? to, int? typeId) =>
		GetAsync<List<WorkoutResponse>>("api/workouts" + Query(from, to, typeId));

	public async Task<WorkoutResponse> LogAsync(LogWorkoutRequest request)
	{
		var response = await SendAsync(() => _http.PostAsJsonAsync("api/workouts", request));
		return (await response.Content.ReadFromJsonAsync<WorkoutResponse>())!;
	}

	public async Task<WorkoutResponse> UpdateAsync(int id, UpdateWorkoutRequest request)
	{
		var response = await SendAsync(() => _http.PutAsJsonAsync($"api/workouts/{id}", request));
		return (await response.Content.ReadFromJsonAsync<WorkoutResponse>())!;
	}

	public Task DeleteAsync(int id) => SendAsync(() => _http.DeleteAsync($"api/workouts/{id}"));

	public Task<WorkoutStatsResponse> GetStatsAsync(DateOnly? from, DateOnly? to, int? typeId) =>
		GetAsync<WorkoutStatsResponse>("api/workouts/stats" + Query(from, to, typeId));

	private static string Query(DateOnly? from, DateOnly? to, int? typeId)
	{
		var query = new List<string>();
		if (from.HasValue)
			query.Add($"from={LocalDate.ToQuery(from.Value)}");
		if (to.HasValue)
			query.Add($"to={LocalDate.ToQuery(to.Value)}");
		if (typeId.HasValue)
			query.Add($"typeId={typeId.Value}");
		return query.Count > 0 ? "?" + string.Join("&", query) : "";
	}

	private async Task<T> GetAsync<T>(string url)
	{
		var response = await SendAsync(() => _http.GetAsync(url));
		return (await response.Content.ReadFromJsonAsync<T>())!;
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

		// A workout or type that was deleted in the meantime, for example on another device.
		if (response.StatusCode == HttpStatusCode.NotFound)
			throw new ApiException("This item no longer exists. Reload the page.");

		await ApiException.EnsureSuccessAsync(response);
		return response;
	}
}
