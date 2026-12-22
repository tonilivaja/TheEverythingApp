using System.Net;
using Microsoft.Extensions.DependencyInjection;

namespace TheEverythingApp.Web.Features.Auth;

// Signs the user out in the app when an API call returns 401, so AuthorizeRouteView in
// App.razor redirects to the login page. Calls to api/auth/ are skipped, because
// CookieAuthenticationStateProvider handles their 401 responses itself.
public class SessionExpiredHandler : DelegatingHandler
{
	private readonly IServiceProvider _services;

	public SessionExpiredHandler(IServiceProvider services)
	{
		_services = services;
	}

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		var response = await base.SendAsync(request, cancellationToken);

		if (response.StatusCode == HttpStatusCode.Unauthorized
			&& request.RequestUri?.AbsolutePath.StartsWith("/api/auth/", StringComparison.OrdinalIgnoreCase) != true)
		{
			// Resolved here and not in the constructor: the provider depends on the HttpClient
			// that this handler is part of.
			_services.GetRequiredService<CookieAuthenticationStateProvider>().MarkSignedOut();
		}

		return response;
	}
}
