using System.Globalization;
using TheEverythingApp.Contracts.Features.Birthdays;
using TheEverythingApp.Web.Features.Habits;

namespace TheEverythingApp.Web.Features.Birthdays;

// A birthday with its next date. Age is the age the person turns on that date; null without a birth year.
public sealed record UpcomingBirthday(BirthdayResponse Birthday, DateOnly Date, int DaysUntil, int? Age);

public static class BirthdayText
{
	// The dashboard shows the birthdays from today to this many days ahead.
	public const int NoticeDays = 3;

	// Sorted by the next birthday, then by name; a birthday today comes first.
	public static List<UpcomingBirthday> ByNext(IEnumerable<BirthdayResponse> birthdays, DateOnly today) =>
		birthdays
			.Select(b =>
			{
				var next = BirthdayCalendar.Next(b.Month, b.Day, today);
				return new UpcomingBirthday(b, next, next.DayNumber - today.DayNumber, BirthdayCalendar.AgeOn(b.Year, next));
			})
			.OrderBy(u => u.DaysUntil)
			.ThenBy(u => u.Birthday.Name, StringComparer.OrdinalIgnoreCase)
			.ToList();

	// The birthdays the dashboard shows: today and the next NoticeDays days.
	public static List<UpcomingBirthday> Soon(IEnumerable<BirthdayResponse> birthdays, DateOnly today) =>
		ByNext(birthdays, today).Where(u => u.DaysUntil <= NoticeDays).ToList();

	public static string MonthName(int month) => CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);

	// For example "14 March 1990", or "14 March" without a year.
	public static string Date(BirthdayResponse birthday) =>
		birthday.Year is { } year ? $"{birthday.Day} {MonthName(birthday.Month)} {year}" : $"{birthday.Day} {MonthName(birthday.Month)}";

	// "Today", "Tomorrow", "In 5 days".
	public static string When(int daysUntil) => daysUntil switch
	{
		0 => "Today",
		1 => "Tomorrow",
		_ => $"In {daysUntil} days"
	};

	// For example "Tomorrow, Fri 25.12.2026." or "Today".
	public static string WhenWithDate(DateOnly date, int daysUntil) =>
		daysUntil == 0 ? "Today" : $"{When(daysUntil)}, {HabitText.Date(date)}";

	public static string WhenWithDate(UpcomingBirthday upcoming) => WhenWithDate(upcoming.Date, upcoming.DaysUntil);

	// The age today: the age on the next birthday, one less when that birthday is not today. Null without a birth year.
	public static int? CurrentAge(UpcomingBirthday upcoming) =>
		upcoming.Age is { } age ? (upcoming.DaysUntil == 0 ? age : age - 1) : null;

	// For example "turns 30"; empty without a birth year.
	public static string Turns(int? age) => age is { } value ? $"turns {value}" : "";
}
