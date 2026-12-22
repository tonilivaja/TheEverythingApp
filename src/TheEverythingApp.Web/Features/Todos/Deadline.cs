namespace TheEverythingApp.Web.Features.Todos;

// The deadline of a to-do is chosen as a period from today; the app turns it into a date and stores the date.
public enum DeadlinePreset
{
	None,
	OneDay,
	TwoDays,
	ThreeDays,
	EndOfWeek,
	EndOfNextWeek,
	EndOfMonth,
	EndOfQuarter,
	EndOfYear
}

public static class Deadline
{
	public static readonly IReadOnlyList<DeadlinePreset> All = Enum.GetValues<DeadlinePreset>();

	// Weeks end on Sunday. On a Sunday, "end of this week" is today. Quarters end on 31.3., 30.6., 30.9. and 31.12.
	public static DateOnly? Resolve(DeadlinePreset preset, DateOnly today)
	{
		var endOfWeek = today.AddDays(6 - ((int)today.DayOfWeek + 6) % 7);
		var quarterEndMonth = (today.Month - 1) / 3 * 3 + 3;

		return preset switch
		{
			DeadlinePreset.OneDay => today.AddDays(1),
			DeadlinePreset.TwoDays => today.AddDays(2),
			DeadlinePreset.ThreeDays => today.AddDays(3),
			DeadlinePreset.EndOfWeek => endOfWeek,
			DeadlinePreset.EndOfNextWeek => endOfWeek.AddDays(7),
			DeadlinePreset.EndOfMonth => new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month)),
			DeadlinePreset.EndOfQuarter => new DateOnly(today.Year, quarterEndMonth, DateTime.DaysInMonth(today.Year, quarterEndMonth)),
			DeadlinePreset.EndOfYear => new DateOnly(today.Year, 12, 31),
			_ => null
		};
	}

	public static string Name(DeadlinePreset preset) => preset switch
	{
		DeadlinePreset.OneDay => "In 1 day",
		DeadlinePreset.TwoDays => "In 2 days",
		DeadlinePreset.ThreeDays => "In 3 days",
		DeadlinePreset.EndOfWeek => "End of this week",
		DeadlinePreset.EndOfNextWeek => "End of next week",
		DeadlinePreset.EndOfMonth => "End of this month",
		DeadlinePreset.EndOfQuarter => "End of this quarter",
		DeadlinePreset.EndOfYear => "End of this year",
		_ => "No deadline"
	};

	// The name and the date, for example "In 2 days · Thu 24.12.2026.".
	public static string Text(DeadlinePreset preset, DateOnly today) =>
		Resolve(preset, today) is { } date ? $"{Name(preset)} · {TodoText.Date(date)}" : Name(preset);
}
