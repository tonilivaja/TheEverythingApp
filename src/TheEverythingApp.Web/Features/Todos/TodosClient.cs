using System.Net;
using System.Net.Http.Json;
using TheEverythingApp.Contracts.Features.Todos;
using TheEverythingApp.Web.Common;

namespace TheEverythingApp.Web.Features.Todos;

// Calls to /api/todos. Every method throws ApiException when the call fails.
public class TodosClient
{
	private readonly HttpClient _http;

	public TodosClient(HttpClient http)
	{
		_http = http;
	}

	// Open and completed to-dos that are not archived.
	public Task<List<TodoResponse>> GetAllAsync() => GetAsync<List<TodoResponse>>("api/todos");

	public Task<List<TodoResponse>> GetArchivedAsync() => GetAsync<List<TodoResponse>>("api/todos/archived");

	public async Task<TodoResponse> CreateAsync(CreateTodoRequest request)
	{
		var response = await SendAsync(() => _http.PostAsJsonAsync("api/todos", request));
		return (await response.Content.ReadFromJsonAsync<TodoResponse>())!;
	}

	public async Task<TodoResponse> UpdateAsync(int id, UpdateTodoRequest request)
	{
		var response = await SendAsync(() => _http.PutAsJsonAsync($"api/todos/{id}", request));
		return (await response.Content.ReadFromJsonAsync<TodoResponse>())!;
	}

	public Task<TodoResponse> SetCompletedAsync(int id, bool completed) =>
		PostAsync<TodoResponse>($"api/todos/{id}/{(completed ? "complete" : "reopen")}");

	public Task<TodoResponse> SetArchivedAsync(int id, bool archived) =>
		PostAsync<TodoResponse>($"api/todos/{id}/{(archived ? "archive" : "restore")}");

	// Returns how many to-dos were archived.
	public async Task<int> ArchiveCompletedAsync() =>
		(await PostAsync<ArchiveCompletedResponse>("api/todos/archive-completed")).Archived;

	public Task DeleteAsync(int id) => SendAsync(() => _http.DeleteAsync($"api/todos/{id}"));

	private async Task<T> GetAsync<T>(string url)
	{
		var response = await SendAsync(() => _http.GetAsync(url));
		return (await response.Content.ReadFromJsonAsync<T>())!;
	}

	private async Task<T> PostAsync<T>(string url)
	{
		var response = await SendAsync(() => _http.PostAsync(url, null));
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

		// A to-do that was deleted in the meantime, for example on another device.
		if (response.StatusCode == HttpStatusCode.NotFound)
			throw new ApiException("This to-do no longer exists. Reload the page.");

		await ApiException.EnsureSuccessAsync(response);
		return response;
	}
}
