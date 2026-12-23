using System.Net;
using System.Net.Http.Json;
using TheEverythingApp.Contracts.Features.Body;
using TheEverythingApp.Web.Common;

namespace TheEverythingApp.Web.Features.Body;

// Calls to /api/body. Every method throws ApiException when the call fails.
public class BodyClient
{
	private readonly HttpClient _http;

	public BodyClient(HttpClient http)
	{
		_http = http;
	}

	// ── Measures ──

	public Task<List<BodyMeasureResponse>> GetMeasuresAsync(bool includeInactive) =>
		GetAsync<List<BodyMeasureResponse>>($"api/body/measures?includeInactive={includeInactive}");

	// Null when the measure does not exist.
	public async Task<BodyMeasureResponse?> GetMeasureAsync(int id)
	{
		var response = await SendAsync(() => _http.GetAsync($"api/body/measures/{id}"), allowNotFound: true);
		return response.StatusCode == HttpStatusCode.NotFound ? null : await response.Content.ReadFromJsonAsync<BodyMeasureResponse>();
	}

	public async Task<BodyMeasureResponse> CreateMeasureAsync(CreateBodyMeasureRequest request)
	{
		var response = await SendAsync(() => _http.PostAsJsonAsync("api/body/measures", request));
		return (await response.Content.ReadFromJsonAsync<BodyMeasureResponse>())!;
	}

	public async Task<BodyMeasureResponse> UpdateMeasureAsync(int id, UpdateBodyMeasureRequest request)
	{
		var response = await SendAsync(() => _http.PutAsJsonAsync($"api/body/measures/{id}", request));
		return (await response.Content.ReadFromJsonAsync<BodyMeasureResponse>())!;
	}

	public Task DeleteMeasureAsync(int id) => SendAsync(() => _http.DeleteAsync($"api/body/measures/{id}"));

	// ── Measurements ──

	// Newest first.
	public Task<List<BodyMeasurementResponse>> GetMeasurementsAsync(int? measureId = null) =>
		GetAsync<List<BodyMeasurementResponse>>("api/body/measurements" + (measureId.HasValue ? $"?measureId={measureId}" : ""));

	public async Task<List<BodyMeasurementResponse>> LogAsync(LogMeasurementsRequest request)
	{
		var response = await SendAsync(() => _http.PostAsJsonAsync("api/body/measurements", request));
		return (await response.Content.ReadFromJsonAsync<List<BodyMeasurementResponse>>())!;
	}

	public async Task<BodyMeasurementResponse> UpdateAsync(int id, UpdateMeasurementRequest request)
	{
		var response = await SendAsync(() => _http.PutAsJsonAsync($"api/body/measurements/{id}", request));
		return (await response.Content.ReadFromJsonAsync<BodyMeasurementResponse>())!;
	}

	public Task DeleteAsync(int id) => SendAsync(() => _http.DeleteAsync($"api/body/measurements/{id}"));

	private async Task<T> GetAsync<T>(string url)
	{
		var response = await SendAsync(() => _http.GetAsync(url));
		return (await response.Content.ReadFromJsonAsync<T>())!;
	}

	private static async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> send, bool allowNotFound = false)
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

		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			if (allowNotFound)
				return response;
			// A measure or measurement that was deleted in the meantime, for example on another device.
			throw new ApiException("This item no longer exists. Reload the page.");
		}

		await ApiException.EnsureSuccessAsync(response);
		return response;
	}
}
