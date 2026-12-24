using System.Globalization;

namespace TheEverythingApp.Tests;

// Dates in [TestCase] arguments are strings ("2026-12-23"), because attributes cannot hold a DateOnly.
public static class TestDates
{
	// Wednesday. The tests that need a "today" use this date unless they test another day.
	public static readonly DateOnly Today = new(2026, 12, 23);

	public static DateOnly D(string date) => DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
