using System.Net;
using System.Net.Http.Json;
using TheEverythingApp.Contracts.Features.Habits;
using TheEverythingApp.Web.Common;

namespace TheEverythingApp.Web.Features.Habits;

// Calls to /api/habits. Every method throws ApiException when the call fails.
public class HabitsClient
{
	private readonly HttpClient _http;

	public HabitsClient(HttpClient http)
	{
		_http = http;
	}

	public Task<List<HabitResponse>> GetAllAsync(bool includeInactive) =>
		GetAsync<List<HabitResponse>>($"api/habits?includeInactive={includeInactive}");

	public async Task<HabitResponse?> GetByIdAsync(int id)
	{
		var response = await SendAsync(() => _http.GetAsync($"api/habits/{id}"), allowNotFound: true);
		return response.StatusCode == HttpStatusCode.NotFound
			? null
			: await response.Content.ReadFromJsonAsync<HabitResponse>();
	}

	public async Task<HabitResponse> CreateAsync(CreateHabitRequest request)
	{
		var response = await SendAsync(() => _http.PostAsJsonAsync("api/habits", request));
		return (await response.Content.ReadFromJsonAsync<HabitResponse>())!;
	}

	public async Task<HabitResponse> UpdateAsync(int id, UpdateHabitRequest request)
	{
		var response = await SendAsync(() => _http.PutAsJsonAsync($"api/habits/{id}", request));
		return (await response.Content.ReadFromJsonAsync<HabitResponse>())!;
	}

	// All habit ids in the new order.
	public Task ReorderAsync(List<int> habitIds) =>
		SendAsync(() => _http.PutAsJsonAsync("api/habits/order", new ReorderHabitsRequest(habitIds)));

	public Task DeleteAsync(int id) => SendAsync(() => _http.DeleteAsync($"api/habits/{id}"));

	public async Task<HabitEntryResponse> LogEntryAsync(int habitId, LogEntryRequest request)
	{
		var response = await SendAsync(() => _http.PostAsJsonAsync($"api/habits/{habitId}/entries", request), allowConflict: true);

		// The app uses its own text, so the date is in the same format as everywhere else in the app.
		if (response.StatusCode == HttpStatusCode.Conflict)
			throw new ApiException($"There is already an entry for {HabitText.Date(request.CompletedAt)}. A habit has at most one entry per day.");

		return (await response.Content.ReadFromJsonAsync<HabitEntryResponse>())!;
	}

	public async Task<HabitEntryResponse> UpdateEntryAsync(int habitId, int entryId, UpdateEntryRequest request)
	{
		var response = await SendAsync(() => _http.PutAsJsonAsync($"api/habits/{habitId}/entries/{entryId}", request));
		return (await response.Content.ReadFromJsonAsync<HabitEntryResponse>())!;
	}

	public Task DeleteEntryAsync(int habitId, int entryId) =>
		SendAsync(() => _http.DeleteAsync($"api/habits/{habitId}/entries/{entryId}"));

	public Task<List<HabitEntryResponse>> GetEntriesAsync(int habitId, DateOnly? from, DateOnly? to)
	{
		var query = new List<string>();
		if (from.HasValue)
			query.Add($"from={LocalDate.ToQuery(from.Value)}");
		if (to.HasValue)
			query.Add($"to={LocalDate.ToQuery(to.Value)}");

		// 'today' decides up to which day a day without a workout is not done (the habit linked to workouts).
		query.Add($"today={LocalDate.ToQuery(LocalDate.Today)}");
		var url = $"api/habits/{habitId}/entries?" + string.Join("&", query);
		return GetAsync<List<HabitEntryResponse>>(url);
	}

	// Entries of all habits from 'from' to 'to', both included.
	public Task<List<HabitEntryResponse>> GetAllEntriesAsync(DateOnly from, DateOnly to) =>
		GetAsync<List<HabitEntryResponse>>(
			$"api/habits/entries?from={LocalDate.ToQuery(from)}&to={LocalDate.ToQuery(to)}&today={LocalDate.ToQuery(LocalDate.Today)}");

	// Labels used before in the habit's entries, most used first.
	public Task<List<string>> GetLabelsAsync(int habitId) =>
		GetAsync<List<string>>($"api/habits/{habitId}/labels");

	public Task<List<HabitStatsResponse>> GetAllStatsAsync(bool includeInactive) =>
		GetAsync<List<HabitStatsResponse>>($"api/habits/stats?includeInactive={includeInactive}&today={LocalDate.ToQuery(LocalDate.Today)}");

	public Task<HabitStatsResponse> GetStatsAsync(int habitId) =>
		GetAsync<HabitStatsResponse>($"api/habits/{habitId}/stats?today={LocalDate.ToQuery(LocalDate.Today)}");

	private async Task<T> GetAsync<T>(string url)
	{
		var response = await SendAsync(() => _http.GetAsync(url));
		return (await response.Content.ReadFromJsonAsync<T>())!;
	}

	private static async Task<HttpResponseMessage> SendAsync(
		Func<Task<HttpResponseMessage>> send, bool allowNotFound = false, bool allowConflict = false)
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

		var allowed = (allowNotFound && response.StatusCode == HttpStatusCode.NotFound)
			|| (allowConflict && response.StatusCode == HttpStatusCode.Conflict);
		if (!allowed)
			await ApiException.EnsureSuccessAsync(response);

		return response;
	}
}
