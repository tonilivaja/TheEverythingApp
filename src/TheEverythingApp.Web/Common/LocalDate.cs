using System.Globalization;

namespace TheEverythingApp.Web.Common;

public static class LocalDate
{
	// The device's calendar date. The API expects the user's local date, not the UTC date.
	public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

	// The format the API reads in query strings.
	public static string ToQuery(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
