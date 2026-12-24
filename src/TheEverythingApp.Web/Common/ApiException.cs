using System.Net;
using System.Text.Json;

namespace TheEverythingApp.Web.Common;

// A failed API call, with a message that can be shown to the user.
public class ApiException : Exception
{
	public ApiException(string message) : base(message)
	{
	}

	public static async Task EnsureSuccessAsync(HttpResponseMessage response)
	{
		if (response.IsSuccessStatusCode)
			return;

		var message = response.StatusCode switch
		{
			HttpStatusCode.Unauthorized => "Your session has expired. Sign in again.",
			HttpStatusCode.NotFound => "Not found. It may have been deleted.",
			HttpStatusCode.BadRequest or HttpStatusCode.Conflict or HttpStatusCode.InternalServerError => await ReadMessageAsync(response),
			_ => null
		};

		throw new ApiException(message ?? $"The request failed ({(int)response.StatusCode}).");
	}

	// 409 and 500 responses carry { "message": "..." }; 400 responses are validation problem details
	// with { "errors": { "Field": ["..."] } }.
	private static async Task<string?> ReadMessageAsync(HttpResponseMessage response)
	{
		try
		{
			using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
			var root = json.RootElement;

			if (root.TryGetProperty("message", out var message))
				return message.GetString();

			if (root.TryGetProperty("errors", out var errors))
			{
				return string.Join(" ", errors.EnumerateObject()
					.SelectMany(field => field.Value.EnumerateArray())
					.Select(error => error.GetString()));
			}
		}
		catch (JsonException)
		{
		}

		return null;
	}
}
