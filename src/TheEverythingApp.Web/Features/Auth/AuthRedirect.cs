namespace TheEverythingApp.Web.Features.Auth;

public static class AuthRedirect
{
	// Only paths inside the app are allowed after login, so a crafted link such as
	// login?returnUrl=https://example.com cannot send the user to another site.
	public static string SafeReturnUrl(string? returnUrl)
	{
		if (string.IsNullOrEmpty(returnUrl)
			|| returnUrl.Contains(':')
			|| returnUrl.StartsWith('/')
			|| returnUrl.StartsWith('\\'))
		{
			return "";
		}

		return returnUrl;
	}
}
