namespace TheEverythingApp.Contracts.Features.Birthdays;

// The date rules of birthdays, shared by the API (validation) and the client (the next birthday and the age).
public static class BirthdayCalendar
{
	public const int MinYear = 1900;

	// Without a year, 29 February exists (it is checked against the leap year 2000).
	public static bool Exists(int month, int day, int? year = null) =>
		month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year ?? 2000, month);

	// The birthday in the given year. 29 February is on 28 February in years that are not leap years.
	public static DateOnly InYear(int month, int day, int year) =>
		new(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));

	// The next birthday on or after today: today itself when the birthday is today.
	public static DateOnly Next(int month, int day, DateOnly today)
	{
		var date = InYear(month, day, today.Year);
		return date >= today ? date : InYear(month, day, today.Year + 1);
	}

	// The age the person turns on the given birthday; null when the birth year is not known.
	public static int? AgeOn(int? year, DateOnly birthday) => year is { } born ? birthday.Year - born : null;
}
